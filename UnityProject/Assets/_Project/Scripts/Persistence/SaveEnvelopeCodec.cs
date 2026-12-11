using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Chu2uDungeon.Persistence
{
    public static class SaveEnvelopeCodec
    {
        public const int ChecksumByteCount = 16;

        public static string NormalizePayloadJson(string payloadJson)
        {
            if (string.IsNullOrEmpty(payloadJson))
                return string.Empty;
            return payloadJson.Replace("\r\n", "\n").Replace('\r', '\n');
        }

        public static string ComputeChecksumHex16(string payloadJson)
        {
            string normalized = NormalizePayloadJson(payloadJson);
            byte[] bytes = Encoding.UTF8.GetBytes(normalized);
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(ChecksumByteCount * 2);
                for (int i = 0; i < ChecksumByteCount; i++)
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        public static SaveEnvelope Wrap(
            string formatId,
            int schemaVersion,
            string payloadJson,
            string appVersion = null,
            DateTime? utcNow = null)
        {
            if (string.IsNullOrWhiteSpace(formatId))
                throw new ArgumentException("formatId cannot be null or whitespace.", nameof(formatId));
            if (schemaVersion < 1)
                throw new ArgumentOutOfRangeException(nameof(schemaVersion), "schemaVersion must be >= 1.");

            string normalizedPayload = NormalizePayloadJson(payloadJson);
            string resolvedAppVersion = appVersion;
            if (string.IsNullOrEmpty(resolvedAppVersion))
                resolvedAppVersion = SafeGetApplicationVersion();

            DateTime timestamp = utcNow?.ToUniversalTime() ?? DateTime.UtcNow;

            return new SaveEnvelope
            {
                magic = SaveEnvelope.CurrentMagic,
                formatId = formatId,
                schemaVersion = schemaVersion,
                appVersion = resolvedAppVersion,
                savedAtUtc = timestamp.ToString("O", CultureInfo.InvariantCulture),
                payloadChecksum = ComputeChecksumHex16(normalizedPayload),
                payloadJson = normalizedPayload
            };
        }

        public static string SerializeEnvelope(SaveEnvelope envelope, bool prettyPrint = true)
        {
            if (envelope == null)
                throw new ArgumentNullException(nameof(envelope));
            return JsonUtility.ToJson(envelope, prettyPrint);
        }

        public static bool TryParseAndVerify(
            string rawEnvelopeJson,
            string expectedFormatId,
            out SaveEnvelope envelope,
            out SaveLoadStatus failureStatus,
            SaveDiagnosticLog log = null)
        {
            envelope = null;
            failureStatus = SaveLoadStatus.Corrupted;

            if (string.IsNullOrWhiteSpace(rawEnvelopeJson))
            {
                log?.AddError("EmptyEnvelope", "Save file is empty or whitespace.");
                return false;
            }

            SaveEnvelope parsed;
            try
            {
                parsed = JsonUtility.FromJson<SaveEnvelope>(rawEnvelopeJson);
            }
            catch (Exception ex)
            {
                log?.AddError("EnvelopeJsonParseError", $"Failed to parse save envelope JSON: {ex.Message}");
                return false;
            }

            if (parsed == null)
            {
                log?.AddError("EnvelopeNull", "Parsed save envelope was null.");
                return false;
            }

            if (!string.Equals(parsed.magic, SaveEnvelope.CurrentMagic, StringComparison.Ordinal))
            {
                failureStatus = SaveLoadStatus.IncompatibleVersion;
                log?.AddError("InvalidMagic", $"Unexpected save magic '{parsed.magic ?? "<null>"}'. Expected '{SaveEnvelope.CurrentMagic}'.");
                return false;
            }

            if (!string.IsNullOrEmpty(expectedFormatId) &&
                !string.Equals(parsed.formatId, expectedFormatId, StringComparison.Ordinal))
            {
                failureStatus = SaveLoadStatus.IncompatibleVersion;
                log?.AddError("FormatIdMismatch", $"FormatId mismatch: expected '{expectedFormatId}', got '{parsed.formatId ?? "<null>"}'.");
                return false;
            }

            if (parsed.schemaVersion < 1)
            {
                failureStatus = SaveLoadStatus.Corrupted;
                log?.AddError("InvalidSchemaVersion", $"Invalid schemaVersion {parsed.schemaVersion}.");
                return false;
            }

            if (string.IsNullOrEmpty(parsed.payloadJson))
            {
                failureStatus = SaveLoadStatus.Corrupted;
                log?.AddError("EmptyPayload", "Save envelope payloadJson is empty.");
                return false;
            }

            if (string.IsNullOrEmpty(parsed.payloadChecksum))
            {
                failureStatus = SaveLoadStatus.Corrupted;
                log?.AddError("MissingChecksum", "Save envelope payloadChecksum is missing.");
                return false;
            }

            string expectedChecksum = ComputeChecksumHex16(parsed.payloadJson);
            if (!ConstantTimeEqualsOrdinalIgnoreCase(parsed.payloadChecksum, expectedChecksum))
            {
                failureStatus = SaveLoadStatus.Corrupted;
                log?.AddError("ChecksumMismatch", "Payload checksum verification failed (file modified or truncated).");
                return false;
            }

            envelope = parsed;
            failureStatus = SaveLoadStatus.Success;
            return true;
        }

        private static bool ConstantTimeEqualsOrdinalIgnoreCase(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= char.ToLowerInvariant(a[i]) ^ char.ToLowerInvariant(b[i]);
            return diff == 0;
        }

        private static string SafeGetApplicationVersion()
        {
            try
            {
                return Application.version ?? "0.0.0";
            }
            catch
            {
                return "0.0.0";
            }
        }
    }
}
