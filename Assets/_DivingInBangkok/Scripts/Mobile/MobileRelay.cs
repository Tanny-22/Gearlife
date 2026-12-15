using System;
using System.IO;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace DivingInBangkok
{
    internal sealed class MobileRelay : IDisposable
    {
        [Serializable]
        private sealed class Request
        {
            public string id, path, credential, body;
        }

        [Serializable]
        private sealed class Reply
        {
            public string id, body;
            public int status;
        }

        [Serializable]
        private sealed class Registration { public string room; public int seconds; }
        [Serializable]
        private sealed class CodeReply { public string code; }
        [Serializable]
        private sealed class Bootstrap { public string code, modulus, exponent, name; }
        [Serializable]
        private sealed class BootstrapReply { public string status, secret, key; }

        private const int MaxMessage = 4096;
        private static readonly UTF8Encoding Utf8 = new(false, true);
        private readonly MobileSession session;
        private readonly ClientWebSocket socket = new();
        private readonly CancellationTokenSource stop = new();
        private readonly byte[] encryptionKey, authenticationKey;
        private volatile bool ready;
        private volatile bool failed;
        public bool Ready => ready;
        public bool Failed => failed;
        public string FailureDetail { get; private set; }
        public string Room { get; }
        public string Secret { get; }
        public string Code { get; private set; }
        private readonly Uri origin;
        private readonly string hostCredential;

        public MobileRelay(Uri origin, string hostCredential, MobileSession session)
        {
            this.session = session;
            this.origin = origin;
            this.hostCredential = hostCredential;
            Room = Encode(RandomBytes(24));
            var master = RandomBytes(32);
            Secret = Encode(master);
            using var derive = new HMACSHA256(master);
            encryptionKey = derive.ComputeHash(Utf8.GetBytes("dib-relay/1/enc"));
            authenticationKey = derive.ComputeHash(Utf8.GetBytes("dib-relay/1/mac"));
            Array.Clear(master, 0, master.Length);

            socket.Options.SetRequestHeader("Authorization", "Bearer " + hostCredential);
            var endpoint = new UriBuilder(origin)
            {
                Scheme = origin.Scheme == Uri.UriSchemeHttps ? "wss" : "ws",
                Port = origin.Port,
                Path = "/_mobile-relay/host/" + Room
            };
            _ = Run(endpoint.Uri);
        }

        private async Task Run(Uri endpoint)
        {
            try
            {
                using (var connect = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
                {
                    connect.CancelAfter(TimeSpan.FromSeconds(8));
                    await socket.ConnectAsync(endpoint, connect.Token).ConfigureAwait(false);
                }
                using (var http = new System.Net.Http.HttpClient())
                {
                    http.Timeout = TimeSpan.FromSeconds(8);
                    http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", hostCredential);
                    var registration = JsonUtility.ToJson(new Registration { room = Room, seconds = session.PairingSeconds() });
                    using var response = await http.PostAsync(new Uri(origin, "/_mobile-relay/register"),
                        new System.Net.Http.StringContent(registration, Utf8, "application/json"), stop.Token).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();
                    Code = JsonUtility.FromJson<CodeReply>(await response.Content.ReadAsStringAsync().ConfigureAwait(false)).code;
                    if (Code == null || Code.Length != 6) throw new InvalidDataException("Invalid code registration.");
                    session.SetRelayCode(Code);
                }
                ready = true;
                var bytes = new byte[MaxMessage + 1];
                while (!stop.IsCancellationRequested)
                {
                    int length = 0;
                    WebSocketReceiveResult part;
                    do
                    {
                        if (length == bytes.Length) throw new InvalidDataException("Oversized relay packet.");
                        part = await socket.ReceiveAsync(new ArraySegment<byte>(bytes, length, bytes.Length - length), stop.Token).ConfigureAwait(false);
                        if (part.MessageType == WebSocketMessageType.Close) return;
                        if (part.MessageType != WebSocketMessageType.Binary) throw new InvalidDataException("Invalid relay packet type.");
                        length += part.Count;
                    } while (!part.EndOfMessage);

                    if (bytes[0] is < 1 or > 3) continue;
                    if (length > 2 && bytes[1] == 0)
                    {
                        var bootstrap = BootstrapPacket(bytes, length);
                        if (bootstrap != null)
                            await socket.SendAsync(new ArraySegment<byte>(bootstrap), WebSocketMessageType.Binary, true, stop.Token).ConfigureAwait(false);
                        continue;
                    }
                    if (length < 66 || bytes[1] != 1) continue;
                    Buffer.BlockCopy(bytes, 2, bytes, 1, length - 2);
                    length--;
                    var request = Decode(bytes, length);
                    if (request == null) continue;
                    var reply = Dispatch(request);
                    var encoded = Seal(bytes[0], Utf8.GetBytes(JsonUtility.ToJson(reply)));
                    await socket.SendAsync(new ArraySegment<byte>(encoded), WebSocketMessageType.Binary, true, stop.Token).ConfigureAwait(false);
                }
            }
            catch (Exception error) when (error is WebSocketException or OperationCanceledException or IOException or InvalidOperationException or System.Net.Http.HttpRequestException or NotSupportedException)
            {
                FailureDetail = error is WebSocketException websocketError
                    ? "WebSocket: " + websocketError.WebSocketErrorCode
                    : "Transport: " + error.GetType().Name;
                if (Debug.isDebugBuild) Debug.LogWarning("Mobile relay: " + FailureDetail);
                // Never include session details or credentials in transport diagnostics.
            }
            finally
            {
                ready = false;
                failed = !stop.IsCancellationRequested;
                socket.Dispose();
            }
        }

        private byte[] BootstrapPacket(byte[] bytes, int length)
        {
            try
            {
                var request = JsonUtility.FromJson<Bootstrap>(Utf8.GetString(bytes, 2, length - 2));
                var modulus = Convert.FromBase64String(request.modulus);
                var exponent = Convert.FromBase64String(request.exponent);
                if (modulus.Length != 256 || exponent.Length != 3 ||
                    exponent[0] != 1 || exponent[1] != 0 || exponent[2] != 1) return null;
                using var rsa = RSA.Create();
                rsa.ImportParameters(new RSAParameters { Modulus = modulus, Exponent = exponent });
                var result = session.JoinCode(request.code, request.name);
                var reply = new BootstrapReply { status = result.status, key = result.key,
                    secret = result.status == "pending" ? Secret : null };
                // OAEP encryption protects the handshake secret sent to this browser's temporary key.
                var encrypted = rsa.Encrypt(Utf8.GetBytes(JsonUtility.ToJson(reply)), RSAEncryptionPadding.OaepSHA1);
                var packet = new byte[encrypted.Length + 2];
                packet[0] = bytes[0];
                packet[1] = 0;
                Buffer.BlockCopy(encrypted, 0, packet, 2, encrypted.Length);
                return packet;
            }
            catch (Exception error) when (error is ArgumentException or FormatException or CryptographicException)
            {
                return null;
            }
        }

        private Request Decode(byte[] source, int length)
        {
            int payloadLength = length - 1 - 32;
            var expected = Tag(1, source, 1, payloadLength);
            int different = 0;
            for (int i = 0; i < expected.Length; i++) different |= expected[i] ^ source[1 + payloadLength + i];
            if (different != 0) return null;

            try
            {
                using var cipher = Aes.Create();
                cipher.Key = encryptionKey;
                cipher.IV = new ArraySegment<byte>(source, 1, 16).ToArray();
                using var decrypt = cipher.CreateDecryptor();
                var data = decrypt.TransformFinalBlock(source, 17, payloadLength - 16);
                return JsonUtility.FromJson<Request>(Utf8.GetString(data));
            }
            catch (Exception error) when (error is CryptographicException or ArgumentException)
            {
                return null;
            }
        }

        private byte[] Seal(byte slot, byte[] data)
        {
            using var cipher = Aes.Create();
            cipher.Key = encryptionKey;
            cipher.GenerateIV();
            using var encrypt = cipher.CreateEncryptor();
            var ciphertext = encrypt.TransformFinalBlock(data, 0, data.Length);
            var result = new byte[1 + 16 + ciphertext.Length + 32];
            result[0] = slot;
            Buffer.BlockCopy(cipher.IV, 0, result, 1, 16);
            Buffer.BlockCopy(ciphertext, 0, result, 17, ciphertext.Length);
            var tag = Tag(2, result, 1, 16 + ciphertext.Length);
            Buffer.BlockCopy(tag, 0, result, 17 + ciphertext.Length, tag.Length);
            return result;
        }

        private byte[] Tag(byte direction, byte[] bytes, int offset, int count)
        {
            using var hmac = new HMACSHA256(authenticationKey);
            var message = new byte[count + 1];
            message[0] = direction;
            Buffer.BlockCopy(bytes, offset, message, 1, count);
            return hmac.ComputeHash(message);
        }

        private Reply Dispatch(Request request)
        {
            var reply = new Reply { id = request.id, status = 400, body = "{}" };
            if (request.id == null || request.id.Length != 36 || request.credential == null ||
                request.credential.Length != 32 || request.body == null || Utf8.GetByteCount(request.body) > 1024)
                return reply;

            try
            {
                reply.body = request.path switch
                {
                    "/join" => JsonUtility.ToJson(session.Join(request.credential, request.body)),
                    "/approval" => JsonUtility.ToJson(session.Approval(request.credential)),
                    "/input" => session.Exchange(request.credential, JsonUtility.FromJson<MobileFrame>(request.body)),
                    "/leave" => session.Leave(request.credential) ? "{\"status\":\"disconnected\"}" : null,
                    _ => null
                };
                reply.status = reply.body == null ? 401 : 200;
            }
            catch (ArgumentException)
            {
                reply.body = "{}";
            }
            return reply;
        }

        private static byte[] RandomBytes(int count)
        {
            var data = new byte[count];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(data);
            return data;
        }

        private static string Encode(byte[] value) =>
            Convert.ToBase64String(value).Replace('+', '-').Replace('/', '_').TrimEnd('=');

        public void Dispose()
        {
            if (!stop.IsCancellationRequested) stop.Cancel();
            // Run owns the socket and disposes it after pending I/O observes cancellation.
        }
    }
}
