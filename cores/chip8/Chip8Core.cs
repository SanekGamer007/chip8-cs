namespace chip8_cs.cores.chip8;

public partial class Chip8Core
{
    public struct Quirks
    {
        public bool EmulateOldShift = true;
        public bool EmulateBuggyJumpOffset = false;
        public bool EmulateOldLoadStore = true;
        public bool EmulateVfReset = true;
        public bool EmulateVBlankWait = false;
        public bool EmulateCarryFlagRegAdd = false;
        public Quirks()
        {
            
        }
    }

    public bool VBlank;
    public bool[] Input = new bool[16];
    public Quirks CurrentQuirks = new Quirks();
    
    protected static readonly byte[] FontData =
    [
        0xF0, 0x90, 0x90, 0x90, 0xF0, // 0
        0x20, 0x60, 0x20, 0x20, 0x70, // 1
        0xF0, 0x10, 0xF0, 0x80, 0xF0, // 2
        0xF0, 0x10, 0xF0, 0x10, 0xF0, // 3
        0x90, 0x90, 0xF0, 0x10, 0x10, // 4
        0xF0, 0x80, 0xF0, 0x10, 0xF0, // 5
        0xF0, 0x80, 0xF0, 0x90, 0xF0, // 6
        0xF0, 0x10, 0x20, 0x40, 0x40, // 7
        0xF0, 0x90, 0xF0, 0x90, 0xF0, // 8
        0xF0, 0x90, 0xF0, 0x10, 0xF0, // 9
        0xF0, 0x90, 0xF0, 0x90, 0x90, // A
        0xE0, 0x90, 0xE0, 0x90, 0xE0, // B
        0xF0, 0x80, 0x80, 0x80, 0xF0, // C
        0xE0, 0x90, 0x90, 0x90, 0xE0, // D
        0xF0, 0x80, 0xF0, 0x80, 0xF0, // E
        0xF0, 0x80, 0xF0, 0x80, 0x80  // F
    ];

    protected byte[] Ram = new byte[4096];
    public bool[] VRam { get; protected set; } = new bool [64 * 32];
    protected UInt16[] Stack = new UInt16[255];
    public UInt16 Pc { get; protected set; }
    protected byte Sc;
    public UInt16 IRegister { get; protected set; }
    public byte[] VRegisters { get; protected set; } = new byte[16];
    public byte DelayTimer;
    public byte SoundTimer;
    public int WaitingKey = -1;
    public bool Powered;
    
    const int RomStart = 0x200;

    public Chip8Core()
    {
        Reset();
    }

    public void Reset()
    {
        Powered = false;
        Ram.AsSpan().Clear();
        VRam.AsSpan().Clear();
        VRegisters.AsSpan().Clear();
        IRegister = 0x0;
        DelayTimer = 0;
        SoundTimer = 0;
        WaitingKey = -1;
        Pc = RomStart;
        Input.AsSpan().Clear();
        Stack.AsSpan().Clear();
        FontData.CopyTo(Ram, 0x50);
    }

    public bool LoadRom(string path)
    {
        try
        {
            byte[] rom = File.ReadAllBytes(path);
            if (rom.Length > 4096 - RomStart)
            {
                Console.WriteLine("Error: RomFile too large.");
                return false;
            }
            rom.CopyTo(Ram, RomStart);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return false;
        }
    }

    public UInt16 GetOpcode()
    {
        UInt16 opcode = (UInt16)(Ram[Pc] << 8 | Ram[Pc + 1]);
        return opcode;
    }

    public bool GetPixel(UInt16 x, UInt16 y)
    {
        if (x >= 64 || y >= 32)
        {
            return false;
        }
        int idx = y * 64 + x;
        return VRam[idx];
    }

    public bool SetPixel(UInt16 x, UInt16 y)
    {
        if (x >= 64 || y >= 32)
        {
            return false;
        }

        int idx = y * 64 + x;
        bool collision = VRam[idx];
        VRam[idx] = !collision;
        return collision;
    }

    public void UpdateTimers()
    {
        if (DelayTimer > 0)
        {
            DelayTimer -= 1;
        }

        if (SoundTimer > 0)
        {
            SoundTimer -= 1;
        }
    }
    public void Run()
    {
        if (!Powered)
        {
            return;
        }
        UInt16 opcode = GetOpcode();
        byte instruction = (byte)((opcode & 0xF000) >> 12);
        byte nibbleX = (byte)((opcode & 0x0F00) >> 8);
        byte nibbleY = (byte)((opcode & 0x00F0) >> 4);
        byte nibbleN = (byte)(opcode & 0x000F);
        byte nibbleNn = (byte)(opcode & 0x00FF);
        UInt16 nibbleNnn = (UInt16)(opcode & 0x0FFF);
        Pc += 2;
        Execute(instruction, nibbleX, nibbleY, nibbleN, nibbleNn, nibbleNnn);
    }

    public void Execute(byte instruction, byte x, byte y, byte n, byte nn, UInt16 nnn)
    {
        switch (instruction)
        {
            case 0x0:
                if (nn == 0xE0)
                {
                    ClearVram();
                } else if (nn == 0xEE)
                {
                    ReturnFromSubroutine();
                }
                break;
            case 0x1:
                Jump(nnn);
                break;
            case 0x2:
                StartSubroutine(nnn);
                break;
            case 0x3:
                SkipIfEqual(x, nn);
                break;
            case 0x4:
                SkipIfNotEqual(x, nn);
                break;
            case 0x5:
                SkipIfRegistersEqual(x,y);
                break;
            case 0x6:
                SetRegister(x, nn);
                break;
            case 0x7:
                AddValue(x, nn);
                break;
            case 0x8:
            {
                byte registerX = VRegisters[x];
                byte registerY = VRegisters[y];
                switch (n)
                {
                    case 0x0:
                        SetRegisterToRegister(x, y);
                        break;
                    case 0x1:
                        MathBinaryOr(x, registerX, registerY);
                        break;
                    case 0x2:
                        MathBinaryAnd(x,registerX, registerY);
                        break;
                    case 0x3:
                        MathBinaryXor(x, registerX, registerY);
                        break;
                    case 0x4:
                        MathAddRegisters(x, registerX, registerY);
                        break;
                    case 0x5:
                        MathSubtractRegisterX(x, registerX, registerY);
                        break;
                    case 0x6:
                        MathShiftRight(x, registerX, registerY);
                        break;
                    case 0x7:
                        MathSubtractRegisterY(x, registerX, registerY);
                        break;
                    case 0xE:
                        MathShiftLeft(x, registerX, registerY);
                        break;
                }
                break;
            }
            case 0x9:
                SkipIfRegistersNotEqual(x,y);
                break;
            case 0xA:
                SetRegisterI(nnn);
                break;
            case 0xB:
                JumpOffset(nnn, VRegisters[x]);
                break;
            case 0xC:
                RandomRegister(x, nn);
                break;
            case 0xD:
                Draw(x, y, n);
                break;
            case 0xE:
            {
                switch (nn)
                {
                    case 0x9E:
                        SkipIfKeyPressed(VRegisters[x]);
                        break;
                    case 0xA1:
                        SkipIfKeyNotPressed(VRegisters[x]);
                        break;
                }

                break;
            }
            case 0xF:
            {
                switch (nn)
                {
                    case 0x07:
                        SetRegisterToDelayTimer(x);
                        break;
                    case 0x15:
                        SetDelayTimerToRegister(x);
                        break;
                    case 0x18:
                        SetSoundTimerToRegister(x);
                        break;
                    case 0x1E:
                        AddToIndexRegister(VRegisters[x]);
                        break;
                    case 0x0A:
                        WaitForKey(x);
                        break;
                    case 0x29:
                        GetFontCharacter(VRegisters[x]);
                        break;
                    case 0x33:
                        SeparateDigits(VRegisters[x]);
                        break;
                    case 0x55:
                        StoreRegisters(x);
                        break;
                    case 0x65:
                        LoadRegisters(x);
                        break;
                }

                break;
            }
        }
    }
}