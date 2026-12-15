using System;
using System.Collections.Generic;

namespace DivingInBangkok
{
    internal enum MobileControlMode { Classic, Motion, Hybrid, Reserved }

    [Serializable]
    internal sealed class MobileFrame
    {
        public int v, seq, mirror, rtt;
        public MobileControlMode controlMode;
        public bool blocked;
        public float steer, gas, brake;
        public bool dashboard, horn, suspended;
        public string action;
    }

    [Serializable]
    internal sealed class MobileVehicleState
    {
        public int v = 1, ack;
        public float speed;
        public string gear = "-", selector = "-", signal = "off", feedback = "";
        public bool engine, parkingBrake, headlights, wipers, wiperAvailable, hornAvailable, automatic, driving;
        public string mode = "Keyboard", connection = "waiting";
    }

    [Serializable]
    internal sealed class MobileReply
    {
        public string status, key;
        public MobileReply(string status, string key = null)
        {
            this.status = status;
            this.key = key;
        }
    }

    internal sealed class MobileSession
    {
        private readonly object gate = new();
        private readonly Queue<MobileFrame> commands = new();
        private string pairingKey, pairingCode, requestKey, rejectedKey, sessionKey;
        private int codeAttempts;
        private double nextCodeAttempt;
        private double pairUntil, pendingUntil, lastInput, reconnectUntil;
        private string device;
        private bool approved, live;
        private int seq;
        private double rateWindow;
        private int rateCount;
        private MobileFrame input;
        private string feedback;
        private string snapshot = "{}";
        private readonly double timeout;
        private static double Now => (double)System.Diagnostics.Stopwatch.GetTimestamp() / System.Diagnostics.Stopwatch.Frequency;

        public MobileSession(double inputTimeout) => timeout = inputTimeout;

        public string NewPairing(double seconds, string previousCode, out string code)
        {
            lock (gate)
            {
                Reset();
                pairingKey = NewKey();
                do { pairingCode = NewCode(); } while (Matches(pairingCode, previousCode));
                code = pairingCode;
                pairUntil = Now + seconds;
                return pairingKey;
            }
        }

        public void Reset()
        {
            lock (gate)
            {
                pairingKey = pairingCode = requestKey = rejectedKey = sessionKey = device = null;
                codeAttempts = 0;
                nextCodeAttempt = 0;
                approved = false;
                ClearInput();
            }
        }

        public MobileReply Join(string token, string name)
        {
            lock (gate)
            {
                Expire();
                if (approved || requestKey != null) return new MobileReply("busy");
                if (!Matches(token, pairingKey) || Now >= pairUntil) return new MobileReply("expired");
                return BeginRequest(name);
            }
        }

        public MobileReply JoinCode(string code, string name)
        {
            lock (gate)
            {
                Expire();
                if (approved || requestKey != null) return new MobileReply("busy");
                if (pairingCode == null || Now >= pairUntil) return new MobileReply("expired");
                if (codeAttempts >= 8) return new MobileReply("locked");
                if (Now < nextCodeAttempt) return new MobileReply("slow");
                nextCodeAttempt = Now + .4;
                if (!Matches(code, pairingCode))
                {
                    return new MobileReply(++codeAttempts >= 8 ? "locked" : "invalid");
                }
                return BeginRequest(name);
            }
        }

        public void SetRelayCode(string code)
        {
            lock (gate)
            {
                if (!approved && requestKey == null && Now < pairUntil) pairingCode = code;
            }
        }

        public int PairingSeconds()
        {
            lock (gate)
            {
                return pairingKey == null ? 0 : (int)Math.Ceiling(Math.Max(0, pairUntil - Now));
            }
        }

        private MobileReply BeginRequest(string name)
        {
            device = CleanLabel(name);
            requestKey = NewKey();
            pendingUntil = Now + 45;
            return new MobileReply("pending", requestKey);
        }

        public MobileReply Approval(string token)
        {
            lock (gate)
            {
                Expire();
                if (Matches(token, rejectedKey)) return new MobileReply("rejected");
                if (!Matches(token, requestKey)) return new MobileReply("expired");
                return approved ? new MobileReply("approved", sessionKey) : new MobileReply("pending");
            }
        }

        public void Decide(bool allow)
        {
            lock (gate)
            {
                Expire();
                if (requestKey == null || approved) return;
                if (!allow)
                {
                    rejectedKey = requestKey;
                    requestKey = device = null;
                    return;
                }
                approved = true;
                pairingKey = pairingCode = null;
                sessionKey = NewKey();
                reconnectUntil = Now + 60;
                pendingUntil = reconnectUntil;
                seq = rateCount = 0;
                rateWindow = Now;
            }
        }

        public bool Leave(string key)
        {
            lock (gate)
            {
                if (!Matches(key, sessionKey)) return false;
                Reset();
                return true;
            }
        }

        public string Exchange(string key, MobileFrame frame)
        {
            lock (gate)
            {
                Expire();
                if (!Matches(key, sessionKey)) return null;
                var now = Now;
                if (now - rateWindow >= 1)
                {
                    rateWindow = now;
                    rateCount = 0;
                }
                if (++rateCount > 90) return snapshot;
                if (!Valid(frame) || frame.seq <= seq || frame.seq - (long)seq > 10000) return snapshot;

                seq = frame.seq;
                lastInput = now;
                reconnectUntil = now + 60;
                if (frame.suspended)
                {
                    ClearInput();
                }
                else
                {
                    live = true;
                    if (input == null || input.controlMode != frame.controlMode || frame.blocked) commands.Clear();
                    input = frame;
                    if (!frame.blocked && frame.controlMode != MobileControlMode.Hybrid &&
                        !string.IsNullOrEmpty(frame.action) && commands.Count < 20) commands.Enqueue(frame);
                }
                return snapshot;
            }
        }

        public bool Consume(bool acceptsDriving, List<MobileFrame> actions, out MobileFrame latest, out int acknowledged)
        {
            lock (gate)
            {
                Expire();
                latest = acceptsDriving ? input : null;
                acknowledged = seq;
                actions.Clear();
                if (acceptsDriving)
                    while (commands.Count > 0) actions.Add(commands.Dequeue());
                else
                {
                    commands.Clear();
                    input = null;
                }
                return live;
            }
        }

        public void Publish(string json) { lock (gate) snapshot = json; }

        public string Status(out string label, out bool pending)
        {
            lock (gate)
            {
                Expire();
                label = device;
                pending = requestKey != null && !approved;
                if (live) return "Connected";
                if (pending) return "Awaiting approval";
                if (approved) return "Waiting for controller";
                return pairingKey != null && Now < pairUntil ? "Ready to scan" : "Disconnected";
            }
        }

        public void Feedback(string message) { lock (gate) feedback = message; }
        public string Feedback() { lock (gate) return feedback ?? ""; }

        private void Expire()
        {
            var now = Now;
            if (now >= pairUntil) pairingKey = pairingCode = null;
            if (live && now - lastInput > timeout) ClearInput();
            if (!approved && requestKey != null && now >= pendingUntil)
                requestKey = device = null;
            if (approved && now >= reconnectUntil) Reset();
        }

        private void ClearInput()
        {
            live = false;
            input = null;
            commands.Clear();
            feedback = null;
        }

        private static bool InRange(float value, float min, float max) =>
            !float.IsNaN(value) && !float.IsInfinity(value) && value >= min && value <= max;

        private static bool Valid(MobileFrame frame)
        {
            if (frame == null || frame.v != 1 || frame.mirror < -1 || frame.mirror > 1 || frame.rtt < 0 || frame.rtt > 1500 ||
                !InRange(frame.steer, -1, 1) || !InRange(frame.gas, 0, 1) || !InRange(frame.brake, 0, 1)) return false;

            if (frame.controlMode != MobileControlMode.Classic && frame.controlMode != MobileControlMode.Motion &&
                frame.controlMode != MobileControlMode.Hybrid) return false;

            return frame.action is null or "" or "P" or "R" or "N" or "D" or "engine" or "parking" or
                "left" or "right" or "hazard" or "lights" or "wipers" or "forward";
        }

        private static string CleanLabel(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Mobile browser";
            var result = new System.Text.StringBuilder();
            foreach (char c in name)
                if (!char.IsControl(c) && c != '<' && c != '>' && result.Length < 48) result.Append(c);
            return result.Length == 0 ? "Mobile browser" : result.ToString();
        }

        private static string NewCode()
        {
            // Discard the incomplete final bucket so every value has equal probability.
            var bytes = new byte[4];
            using var random = System.Security.Cryptography.RandomNumberGenerator.Create();
            uint number;
            do
            {
                random.GetBytes(bytes);
                number = BitConverter.ToUInt32(bytes, 0);
            } while (number >= 4294000000u);
            return (number % 1000000u).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string NewKey()
        {
            var bytes = new byte[24];
            using var random = System.Security.Cryptography.RandomNumberGenerator.Create();
            random.GetBytes(bytes);
            return Convert.ToBase64String(bytes).Replace('+','-').Replace('/','_').TrimEnd('=');
        }

        private static bool Matches(string candidate, string expected)
        {
            if (candidate == null || expected == null || candidate.Length != expected.Length) return false;
            int difference = 0;
            for (int i = 0; i < expected.Length; i++) difference |= candidate[i] ^ expected[i];
            return difference == 0;
        }
    }
}

