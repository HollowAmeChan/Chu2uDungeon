using System;

namespace Chu2uDungeon.Persistence
{
    [Serializable]
    public sealed class SaveEnvelope
    {
        public const string CurrentMagic = "CHU2U_SAVE";

        public string magic = CurrentMagic;
        public string formatId;
        public int schemaVersion;
        public string appVersion;
        public string savedAtUtc;
        public string payloadChecksum;
        public string payloadJson;
    }
}
