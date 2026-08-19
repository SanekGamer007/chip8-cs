using System.Collections.Frozen;
using System.Numerics;
using chip8_cs.cores.chip8;
using Raylib_cs;

const int emuWidth = 64;
const int emuHeight = 32;
const double timerRate = 1.0 / 60.0;

Raylib.InitWindow(emuWidth * 8, emuHeight * 8,"chip8_cs");
Raylib.SetWindowState(ConfigFlags.ResizableWindow);
Raylib.SetTargetFPS(60);

var timerAccumulator = 0.0d;
int hzPerSecond = 20000;
bool unlockedSpeed = false;


RenderTexture2D viewportTexture = Raylib.LoadRenderTexture(emuWidth, emuHeight);
Color[] pixels = new Color[emuWidth * emuHeight];
Chip8Core chip8Cpu = new Chip8Core();

string currentRomPath = "";

var keyMap = new Dictionary<KeyboardKey, byte>()
{
    [KeyboardKey.One] = 0x1, [KeyboardKey.Two] = 0x2, [KeyboardKey.Three] = 0x3, [KeyboardKey.Four] = 0xC,
    [KeyboardKey.Q] = 0x4, [KeyboardKey.W] = 0x5, [KeyboardKey.E] = 0x6, [KeyboardKey.R] = 0xD,
    [KeyboardKey.A] = 0x7, [KeyboardKey.S] = 0x8, [KeyboardKey.D] = 0x9, [KeyboardKey.F] = 0xE, 
    [KeyboardKey.Z] = 0xA, [KeyboardKey.X] = 0x0, [KeyboardKey.C] = 0xB, [KeyboardKey.V] = 0xF,
};

void CheckInput()
{
    foreach (var key in keyMap)
    {
        chip8Cpu.Input[key.Value] = Raylib.IsKeyDown(key.Key);
    }
}

while (!Raylib.WindowShouldClose())
{
    double frameStartTime = Raylib.GetTime();
    timerAccumulator += Raylib.GetFrameTime();
    var windowWidth = Raylib.GetScreenWidth();
    var windowHeight = Raylib.GetScreenHeight();

    var scaleX = (float)windowWidth / emuWidth;
    var scaleY = (float)windowHeight / emuHeight;

    var viewportWidth = emuWidth * scaleX;
    var viewportHeight = emuHeight * scaleY;

    var renderTextureDest = new Rectangle(
        (windowWidth - viewportWidth) / 2.0f,
        (windowHeight - viewportHeight) / 2.0f,
        viewportWidth, viewportHeight
        );

    var renderTextureSrc = new Rectangle(
        0.0f,
        0.0f,
        emuWidth,
        emuHeight
        );
    Vector2 renderTextureOrig = Vector2.Zero;

    int instructionsPerFrame = hzPerSecond / 60;
    UInt64 InstructionsThisFrame = 0;

    chip8Cpu.VBlank = true;
    
    if (Raylib.IsKeyPressed(KeyboardKey.P))
    {
        if (currentRomPath != "")
        {
            chip8Cpu.Reset();
            chip8Cpu.LoadRom(currentRomPath);
            chip8Cpu.Powered = true;
        }
    }

    if (Raylib.IsKeyPressed(KeyboardKey.U))
    {
        unlockedSpeed = !unlockedSpeed;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Equal) || Raylib.IsKeyPressed(KeyboardKey.KpAdd))
    {
        hzPerSecond += 1000;
    }
    if (Raylib.IsKeyPressed(KeyboardKey.Minus) || Raylib.IsKeyPressed(KeyboardKey.KpSubtract))
    {
        hzPerSecond -= 1000;
    }
    if (Raylib.IsFileDropped())
    {
        string[] droppedFiles = Raylib.GetDroppedFiles();
        if (droppedFiles.Length > 0)
        {
            string romPath = droppedFiles[0];
            Console.WriteLine($"Loading ROM: {romPath}");
            chip8Cpu.Reset();
            if (chip8Cpu.LoadRom(romPath))
            {
                currentRomPath = romPath;
                chip8Cpu.Powered = true;
            }
        }
    }
    
    if (chip8Cpu.Powered)
    {
        CheckInput();
        if (timerAccumulator >= timerRate)
        {
            chip8Cpu.UpdateTimers();
            timerAccumulator = 0.0;
        }
        if (!unlockedSpeed)
        {
            for (int i = 0; i < instructionsPerFrame; i++)
            {
                chip8Cpu.Run();
                InstructionsThisFrame++;
            }
        }
        else
        {
            while (true)
            {
                for (int i = 0; i < 1024; i++)
                {
                    chip8Cpu.Run();
                    InstructionsThisFrame++;
                }

                if ((Raylib.GetTime() - frameStartTime) >= (1.0 / 60)) break;
            }
        }
    }


    for (int y = 0; y < emuHeight; y++)
    {
        for (int x = 0; x < emuWidth; x++)
        {
            bool pixel = chip8Cpu.VRam[y * emuWidth + x];
            if (pixel)
            {
                pixels[y * emuWidth + x] = Color.White;
            }
        }
    }
    Raylib.UpdateTexture(viewportTexture.Texture, pixels);
    pixels.AsSpan().Clear();
    
    Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        Raylib.DrawTexturePro(viewportTexture.Texture,
            renderTextureSrc,
            renderTextureDest,
            renderTextureOrig,
            0,
            Color.White
            );
            UInt64 RealHZPerSecond = InstructionsThisFrame * 60;
        Raylib.DrawText($"HZ: {RealHZPerSecond}", 0,0,20,Color.Red);
        Raylib.DrawText($"Target HZ: {hzPerSecond}", 0,20,20,Color.Red);
        Raylib.DrawText($"Unlocked: {unlockedSpeed}", 0, 40, 20, Color.Red);
    Raylib.EndDrawing();
}
Raylib.UnloadRenderTexture(viewportTexture);
Raylib.CloseWindow();

return 0;