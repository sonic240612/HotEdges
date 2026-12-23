namespace HotEdgesCore
{
    /// <summary>
    /// Platform-neutral Windows virtual key code constants used by domain models and key mappers
    /// so core logic does not depend on Win32 P/Invoke declarations.
    /// </summary>
    public static class VirtualKeyCodes
    {
        public const int LeftButton = 0x01;
        public const int RightButton = 0x02;
        public const int MiddleButton = 0x04;

        public const int Backspace = 0x08;
        public const int Tab = 0x09;
        public const int Enter = 0x0D;
        public const int Shift = 0x10;
        public const int Control = 0x11;
        public const int Alt = 0x12;
        public const int Pause = 0x13;
        public const int CapsLock = 0x14;
        public const int Escape = 0x1B;
        public const int Space = 0x20;
        public const int PageUp = 0x21;
        public const int PageDown = 0x22;
        public const int End = 0x23;
        public const int Home = 0x24;
        public const int Left = 0x25;
        public const int Up = 0x26;
        public const int Right = 0x27;
        public const int Down = 0x28;
        public const int PrintScreen = 0x2C;
        public const int Insert = 0x2D;
        public const int Delete = 0x2E;

        public const int Digit0 = 0x30;
        public const int Digit9 = 0x39;
        public const int KeyA = 0x41;
        public const int KeyZ = 0x5A;

        public const int LeftWin = 0x5B;
        public const int RightWin = 0x5C;
        public const int Apps = 0x5D;

        public const int NumPadDivide = 0x6F;
        public const int F1 = 0x70;
        public const int F24 = 0x87;

        public const int LeftShift = 0xA0;
        public const int RightShift = 0xA1;
        public const int LeftControl = 0xA2;
        public const int RightControl = 0xA3;
        public const int LeftAlt = 0xA4;
        public const int RightAlt = 0xA5;

        public const int VolumeMute = 0xAD;
        public const int VolumeDown = 0xAE;
        public const int VolumeUp = 0xAF;
        public const int MediaNextTrack = 0xB0;
        public const int MediaPrevTrack = 0xB1;
        public const int MediaStop = 0xB2;
        public const int MediaPlayPause = 0xB3;

        public const int FirstPrintableAscii = 33;
        public const int LastPrintableAscii = 126;
    }
}
