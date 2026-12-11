using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Chu2uDungeon.Persistence
{
    /// <summary>
    /// Strict whitelist validator for persistence slot keys to prevent path traversal and invalid OS filenames.
    /// </summary>
    public static class SaveSlotKeyValidator
    {
        public const int MaxSlotKeyLength = 64;

        private static readonly HashSet<string> ReservedDeviceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public static bool IsValid(string slotKey)
        {
            return TryValidate(slotKey, out _);
        }

        public static bool TryValidate(string slotKey, out string reason)
        {
            if (string.IsNullOrEmpty(slotKey))
            {
                reason = "Slot key cannot be null or empty.";
                return false;
            }

            if (slotKey.Length > MaxSlotKeyLength)
            {
                reason = $"Slot key exceeds maximum length of {MaxSlotKeyLength} characters.";
                return false;
            }

            char first = slotKey[0];
            if (!IsAsciiAlphaNumeric(first))
            {
                reason = "Slot key must begin with an ASCII letter or digit.";
                return false;
            }

            for (int i = 0; i < slotKey.Length; i++)
            {
                char c = slotKey[i];
                if (!IsAsciiAlphaNumeric(c) && c != '_' && c != '-')
                {
                    reason = $"Slot key contains disallowed character '{c}'. Only [A-Za-z0-9_-] are permitted.";
                    return false;
                }
            }

            if (ReservedDeviceNames.Contains(slotKey))
            {
                reason = $"Slot key '{slotKey}' is a reserved OS device name.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public static void ValidateOrThrow(string slotKey)
        {
            if (!TryValidate(slotKey, out string reason))
                throw new ArgumentException(reason, nameof(slotKey));
        }

        /// <summary>
        /// Converts an arbitrary user-facing label into a safe deterministic whitelist slot key.
        /// </summary>
        public static string SanitizeToSlotKey(string displayName, string fallbackPrefix = "slot")
        {
            string safePrefix = IsValid(fallbackPrefix) ? fallbackPrefix : "slot";
            if (string.IsNullOrWhiteSpace(displayName))
                return $"{safePrefix}_{ComputeShortHash(Guid.NewGuid().ToString("N"))}";

            string trimmed = displayName.Trim();
            if (TryValidate(trimmed, out _))
                return trimmed;

            var sb = new StringBuilder(MaxSlotKeyLength);
            bool lastWasSeparator = false;
            for (int i = 0; i < trimmed.Length && sb.Length < 48; i++)
            {
                char c = trimmed[i];
                if (IsAsciiAlphaNumeric(c))
                {
                    sb.Append(c);
                    lastWasSeparator = false;
                }
                else if ((c == '-' || c == '_' || char.IsWhiteSpace(c)) && sb.Length > 0 && !lastWasSeparator)
                {
                    sb.Append('_');
                    lastWasSeparator = true;
                }
            }

            while (sb.Length > 0 && (sb[sb.Length - 1] == '_' || sb[sb.Length - 1] == '-'))
                sb.Remove(sb.Length - 1, 1);

            string hash = ComputeShortHash(trimmed);
            string candidate = sb.Length > 0 ? $"{sb}_{hash}" : $"{safePrefix}_{hash}";
            if (candidate.Length > MaxSlotKeyLength)
                candidate = candidate.Substring(0, MaxSlotKeyLength);

            return IsValid(candidate) ? candidate : $"{safePrefix}_{hash}";
        }

        private static bool IsAsciiAlphaNumeric(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
        }

        private static string ComputeShortHash(string input)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? string.Empty));
                var sb = new StringBuilder(8);
                for (int i = 0; i < 4; i++)
                    sb.Append(bytes[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
