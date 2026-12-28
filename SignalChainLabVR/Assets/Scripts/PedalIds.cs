namespace SignalChainLabVR
{
    public enum PedalId
    {
        Wah = 0,
        FuzzWar = 1,
        MomentaryDelay = 2
    }

    public static class PedalIds
    {
        public static readonly PedalId[] All =
        {
            PedalId.Wah,
            PedalId.FuzzWar,
            PedalId.MomentaryDelay
        };

        public static readonly PedalId[] DefaultOrder =
        {
            PedalId.Wah,
            PedalId.FuzzWar,
            PedalId.MomentaryDelay
        };

        public static string ChainLabel(PedalId id)
        {
            switch (id)
            {
                case PedalId.Wah: return "Wah";
                case PedalId.FuzzWar: return "Fuzz War";
                default: return "Delay";
            }
        }

        public static string ControlLabel(PedalId id)
        {
            switch (id)
            {
                case PedalId.Wah: return "CRY BABY WAH";
                case PedalId.FuzzWar: return "FUZZ WAR";
                default: return "MOMENTARY DELAY";
            }
        }

        public static string ModelFile(PedalId id)
        {
            switch (id)
            {
                case PedalId.Wah: return "CryBabyWah.glb";
                case PedalId.FuzzWar: return "FuzzWarReal.glb";
                default: return "QuickstepDelay.glb";
            }
        }
    }
}
