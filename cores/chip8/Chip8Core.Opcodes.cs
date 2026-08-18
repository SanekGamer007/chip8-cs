namespace chip8_cs.cores.chip8;

public partial class Chip8Core
{
    protected void ClearVram()
    {
        VRam.AsSpan().Clear();
    }

    protected void Jump(UInt16 address)
    {
        Pc = address;
    }

    protected void ReturnFromSubroutine()
    {
        Sc -= 1;
        Pc = Stack[Sc];
    }

    protected void StartSubroutine(UInt16 address)
    {
        Stack[Sc] = Pc;
        Sc += 1;
        Jump(address);
    }

    protected void SkipIfEqual(byte vReg, byte value)
    {
        if (VRegisters[vReg] == value)
        {
            Pc += 2;
        }
    }
    protected void SkipIfNotEqual(byte vReg, byte value)
    {
        if (VRegisters[vReg] != value)
        {
            Pc += 2;
        }
    }
    protected void SkipIfRegistersEqual(byte vxReg, byte vyReg)
    {
        if (VRegisters[vxReg] == VRegisters[vyReg])
        {
            Pc += 2;
        }
    }
    protected void SetRegister(byte vReg, byte value)
    {
        VRegisters[vReg] = value;
    }
    protected void AddValue(byte vReg, byte value)
    {
        int sum = VRegisters[vReg] + value;
        VRegisters[vReg] = (byte)sum;
        if (CurrentQuirks.EmulateCarryFlagRegAdd)
        {
            if (sum > 255)
            {
                VRegisters[0xF] = 1;
            }
        }
    }
    protected void SkipIfRegistersNotEqual(byte vxReg, byte vyReg)
    {
        if (VRegisters[vxReg] != VRegisters[vyReg])
        {
            Pc += 2;
        }
    }
    protected void SetRegisterToRegister(byte vxReg, byte vyReg)
    {
        VRegisters[vxReg] = VRegisters[vyReg];
    }

    protected void MathBinaryOr(byte vxReg, byte registerX, byte registerY)
    {
        VRegisters[vxReg] = (byte)(registerX | registerY);
        if (CurrentQuirks.EmulateVfReset)
        {
            VRegisters[0xF] = 0;
        }
    }

    protected void MathBinaryAnd(byte vxReg, byte registerX, byte registerY)
    {
        VRegisters[vxReg] = (byte)(registerX & registerY);
        if (CurrentQuirks.EmulateVfReset)
        {
            VRegisters[0xF] = 0;
        }
    }
    protected void MathBinaryXor(byte vxReg, byte registerX, byte registerY)
    {
        VRegisters[vxReg] = (byte)(registerX ^ registerY);
        if (CurrentQuirks.EmulateVfReset)
        {
            VRegisters[0xF] = 0;
        }
    }

    protected void MathAddRegisters(byte vxReg, byte registerX, byte registerY)
    {
        int sum = registerX + registerY;
        VRegisters[vxReg] = (byte)sum;
        if (sum > 255)
        {
            VRegisters[0xF] = 1;
        }
        else
        {
            VRegisters[0xF] = 0;
        }
    }
    protected void MathSubtractRegisterX(byte vxReg, byte registerX, byte registerY)
    {
        VRegisters[vxReg] = (byte)(registerX - registerY);
        if (registerX >= registerY) {
            VRegisters[0xF] = 1;
        } else {
            VRegisters[0xF] = 0;
        }
    }
    protected void MathShiftRight(byte vxReg, byte registerX, byte registerY)
    {
        if (CurrentQuirks.EmulateOldShift)
        {
            VRegisters[vxReg] = (byte)(registerY >> 1);
        }
        else
        {
            VRegisters[vxReg] = (byte)(registerX >> 1);
        }
        VRegisters[0xF] = (byte)(registerX & 0x1);
    }
    protected void MathSubtractRegisterY(byte vxReg, byte registerX, byte registerY)
    {
        VRegisters[vxReg] = (byte)(registerY - registerX);
        if (registerX > registerY) {
            VRegisters[0xF] = 0;
        } else {
            VRegisters[0xF] = 1;
        }
    }
    protected void MathShiftLeft(byte vxReg, byte registerX, byte registerY)
    {
        if (CurrentQuirks.EmulateOldShift)
        {
            VRegisters[vxReg] = (byte)(registerY << 1);
        }
        else
        {
            VRegisters[vxReg] = (byte)(registerX << 1);
        }
        VRegisters[0xF] = (byte)( (registerX & 0x80) >> 7 );
    }
    protected void SetRegisterI(UInt16 value)
    {
        IRegister = value;
    }
    protected void JumpOffset(UInt16 address, byte registerX)
    {
        if (CurrentQuirks.EmulateBuggyJumpOffset)
        {
            Jump((UInt16)(address + registerX));
        }
        else
        {
            Jump((UInt16)(address + VRegisters[0]));
        }
    }
    protected void RandomRegister(byte vxReg, byte comparator)
    {
        VRegisters[vxReg] = (byte)(Random.Shared.Next(0, 256) & comparator);
    }
    protected void Draw(byte vxReg, byte vyReg, UInt16 height)
    {
        if (CurrentQuirks.EmulateVBlankWait)
        {
            if (!VBlank)
            {
                Pc -= 2;
                return;
            }
        }
        UInt16 x = (UInt16)(VRegisters[vxReg] & 63);
        UInt16 y = (UInt16)(VRegisters[vyReg] & 31);
        VRegisters[0xF] = 0;
        for (int row = 0; row < height; row++)
        {
            byte spriteByte = Ram[IRegister + row];
            for (int i = 0; i < 8; i++)
            {
                UInt16 cordX = (UInt16)(x + i);
                UInt16 cordY = (UInt16)(y + row);
                if (cordX >= 64 || cordY >= 32)
                {
                    continue;
                }
                bool isPixelOn = ((spriteByte >> (7 - i)) & 1) != 0;
                if (!isPixelOn)
                {
                    continue;
                }

                if (SetPixel(cordX, cordY))
                {
                    VRegisters[0xF] = 1;
                }
            }
        }

        if (CurrentQuirks.EmulateVBlankWait)
        {
            VBlank = false;
        }
    }
    protected void SkipIfKeyPressed(byte registerX)
    {
        if (Input[registerX & 0xF])
        {
            Pc += 2;
        }
    }
    protected void SkipIfKeyNotPressed(byte registerX)
    {
        if (Input[registerX & 0xF] != true)
        {
            Pc += 2;
        }
    }
    protected void SetRegisterToDelayTimer(byte vxReg)
    {
        VRegisters[vxReg] = DelayTimer;
    }

    protected void WaitForKey(byte vxReg)
    {
        Pc -= 2;
        if (WaitingKey == -1)
        {
            for (int i = 0; i < Input.Length; i++)
            {
                if (Input[i])
                {
                    WaitingKey = i;
                }
            }
        }
        else
        {
            if (!Input[WaitingKey])
            {
                VRegisters[vxReg] = (byte)WaitingKey;
                WaitingKey = -1;
                Pc += 2;
            }
        }
    }
    protected void SetDelayTimerToRegister(byte registerX)
    {
        DelayTimer = registerX;
    }
    protected void SetSoundTimerToRegister(byte registerX)
    {
        SoundTimer = registerX;
    }
    protected void AddToIndexRegister(byte registerX)
    {
        IRegister += registerX;
    }

    protected void GetFontCharacter(byte registerX)
    {
        IRegister = (UInt16)( 0x50 + (5 * registerX) );
    }

    protected void SeparateDigits(byte registerX)
    {
        Ram[IRegister] = (byte)(registerX / 100);
        Ram[IRegister + 1] = (byte)( (registerX / 10) % 10);
        Ram[IRegister + 2] = (byte)(registerX % 10);
    }

    protected void StoreRegisters(byte vxReg)
    {
        for (int i = 0; i < vxReg + 1; i++)
        {
            Ram[IRegister + i] = VRegisters[i];
        }

        if (CurrentQuirks.EmulateOldLoadStore)
        {
            IRegister += (UInt16)(vxReg + 1);
        }
    }

    protected void LoadRegisters(byte vxReg)
    {
        for (int i = 0; i < vxReg + 1; i++)
        {
            VRegisters[i] = Ram[IRegister + i];
        }
        if (CurrentQuirks.EmulateOldLoadStore)
        {
            IRegister += (UInt16)(vxReg + 1);
        }
    }
}