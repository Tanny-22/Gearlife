using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace DivingInBangkok
{
    internal static class MobileRelayEnrollment
    {
        [Serializable] internal sealed class Device { public string id; }
        [Serializable] internal sealed class Reply
        {
            public string status, code, id;
            public int seconds;
            public Device[] devices;
        }
        [Serializable] internal sealed class Body { public string code, credential, id; }

        internal static async Task<Reply> Send(Uri origin, string operation, string credential,
            Body body, CancellationToken cancel)
        {
            if (origin.Scheme != Uri.UriSchemeHttps) throw new ArgumentException("Trusted HTTPS relay required.");
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            if (credential != null) http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", credential);
            using var response = await http.PostAsync(new Uri(origin, "/_mobile-relay/enroll/" + operation),
                new StringContent(JsonUtility.ToJson(body ?? new Body()), Encoding.UTF8, "application/json"), cancel);
            // Never expose a response body, credential or request URL fragment in a log/error.
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                throw new InvalidOperationException("Relay server needs the PC setup update.");
            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                throw new InvalidOperationException("Too many attempts. Wait one minute and try again.");
            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                throw new InvalidOperationException("PC/setup limit reached. Revoke unused PCs or wait for setup codes to expire.");
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(operation == "claim"
                    ? "Setup code is invalid, expired or already used. Request a new code from the owner PC."
                    : "Owner authorization required. Use the original authorized owner PC.");
            string content = await response.Content.ReadAsStringAsync();
            if (content.Length > 8192) throw new InvalidOperationException("Invalid relay response.");
            return JsonUtility.FromJson<Reply>(content) ?? throw new InvalidOperationException("Invalid relay response.");
        }

        internal static string NewCredential()
        {
            string Random(int count)
            {
                var data = new byte[count];
                using var rng = RandomNumberGenerator.Create();
                rng.GetBytes(data);
                return Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            }
            return "dib1." + Random(16) + "." + Random(32);
        }
    }
}
