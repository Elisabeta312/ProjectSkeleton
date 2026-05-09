using Silk.NET.Core.Native;
using Silk.NET.Maths;
using Silk.NET.SDL;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Diagnostics;
using System.Media;
using System.Linq;

namespace TheAdventure;

public static class Program
{

    public static void Main()
    {
        var sdl= new Sdl(new SdlContext());

        UInt64 framesRenderedCounter=0;
        var timer =Stopwatch.StartNew();

        ReadOnlySpan<byte> keyboardState;
        unsafe
        {
         keyboardState=new(sdl.GetKeyboardState(null), (int)KeyCode.Count);
        }

        Span<byte> mouseButtonStates=stackalloc byte[(int)MouseButton.Count];
        var ev =new Event();

        var sdlInitResult=sdl.Init(Sdl.InitVideo | Sdl.InitAudio | Sdl.InitEvents | Sdl.InitTimer | Sdl.InitGamecontroller |
                                     Sdl.InitJoystick);
        if(sdlInitResult<0)
        {
            throw new InvalidOperationException("Failed to initialize SDL.");
        }

        IntPtr window;
        unsafe
        {
            window=(IntPtr)sdl.CreateWindow(
                "The Adventure", Sdl.WindowposUndefined, Sdl.WindowposUndefined, 800, 800,
                (uint)WindowFlags.Resizable | (uint)WindowFlags.AllowHighdpi
            );

            if(window == IntPtr.Zero)
            {
                var ex=sdl.GetErrorAsException();
                if(ex != null)
                {
                    throw ex;
                }

                throw new Exception("Failed to create window.");
            }
        }

        IntPtr renderer;
        unsafe
        {
            renderer=(IntPtr)sdl.CreateRenderer((Window*)window, -1, (uint)RendererFlags.Accelerated);
            sdl.RenderSetVSync((Renderer*)renderer, 1);
        }

        if(renderer == IntPtr.Zero)
        {
            var ex=sdl.GetErrorAsException();
            if(ex != null)
            {
                throw ex;
            }

            throw new Exception("Failed to create renderer.");
        }

        IntPtr backgroundTexture;
        IntPtr playerTexture;
        IntPtr enemyTexture;
        IntPtr treasureTexture;
        IntPtr heartTexture;
        SoundPlayer coinSound=new SoundPlayer(Path.Combine(AppContext.BaseDirectory, "Assets", "coin.wav"));
        SoundPlayer hurtSound=new SoundPlayer(Path.Combine(AppContext.BaseDirectory, "Assets", "hurt.wav"));

        unsafe
        {
            backgroundTexture=LoadTexture(sdl, renderer, "Assets/ground.png");
            playerTexture=LoadTexture(sdl, renderer, "Assets/player.png");
            enemyTexture=LoadTexture(sdl, renderer, "Assets/enemy.png");
            treasureTexture=LoadTexture(sdl, renderer, "Assets/treasure.png");
            heartTexture=LoadTexture(sdl, renderer, "Assets/heart.png");
        }

        Random random=new Random();
        Player player=new Player(380f, 380f, 36f, 260f);

        (float x, float y, float w, float h)[] walls=new[]
        {
            (200f, 200f, 200f, 20f),
            (400f, 400f, 20f, 200f),
            (100f, 500f, 250f, 20f),
        };

        Treasure treasure=new Treasure(200f, 200f, 22f);
        Enemy[] enemies=new Enemy[3];

        int score=0;
        int highScore= HighScoreManager.LoadHighScoreAsync().GetAwaiter().GetResult();
        int lives=3;
        bool gameOver=false;
        bool paused =false;

        void SpawnTreasure(int windowWidth, int windowHeight)
        {
            bool validPosition=false;

            while(!validPosition)
            {
                treasure.X =random.Next(40,Math.Max(41, windowWidth - 60));
                treasure.Y=random.Next(40, Math.Max(41,windowHeight - 60));
                validPosition=true;

                foreach(var wall in walls)
                {
                    if(RectsIntersect(
                        treasure.X, treasure.Y, treasure.Size, treasure.Size,
                        wall.x, wall.y, wall.w, wall.h))
                    {
                        validPosition= false;
                        break;
                    }
                }

                if(RectsIntersect(
                    treasure.X, treasure.Y, treasure.Size, treasure.Size,
                    player.X, player.Y, player.Size, player.Size))
                {
                    validPosition=false;
                }
            }
        }

        Enemy CreateEnemy(int windowWidth, int windowHeight)
        {
            while(true)
            {
                Enemy enemy=new Enemy
                {
                    X= random.Next(50, Math.Max(51,windowWidth- 100)),
                    Y =random.Next(50, Math.Max( 51,windowHeight-100)),
                    Size=34f,
                    SpeedX =random.Next(90,170),
                    SpeedY= random.Next(90, 170),
                };

                bool validPosition=true;
                foreach(var wall in walls)
                {
                    if(RectsIntersect(
                        enemy.X, enemy.Y, enemy.Size, enemy.Size,
                        wall.x, wall.y, wall.w, wall.h))
                    {
                        validPosition=false; break;
                    }
                }

                if(RectsIntersect(enemy.X, enemy.Y, enemy.Size, enemy.Size,player.X, player.Y, player.Size, player.Size))
                {
                    validPosition=false;
                }

                if(validPosition)
                {
                    return enemy;
                }
            }
        }

        void ResetGame(int windowWidth, int windowHeight)
        {
            player.ResetPosition();
            score=0;
            lives=3;
            gameOver=false;

            enemies=new Enemy[3];
            for(int i=0;i<enemies.Length; i++)
            {
                enemies[i]=CreateEnemy(windowWidth, windowHeight);
            }

            SpawnTreasure(windowWidth, windowHeight);
        }

        ResetGame(800, 800);

        bool quit=false;
        while(!quit)
        {
            while(sdl.PollEvent(ref ev) != 0)
            {
                if(ev.Type == (uint)EventType.Quit)
                {
                    quit=true;
                    break;
                }

                switch (ev.Type)
                {
                    case (uint)EventType.Mousebuttondown:
                        {
                            mouseButtonStates[ev.Button.Button]=1;
                            break;
                        }
                    case (uint)EventType.Mousebuttonup:
                        {
                            mouseButtonStates[ev.Button.Button]=0;
                            break;
                        }
                    case (uint)EventType.Keydown:
                        {
                            var key=(KeyCode)ev.Key.Keysym.Scancode;

                            if(key == KeyCode.P && !gameOver)
                            {
                                paused=!paused;
                            }

                            Console.WriteLine($"Key down: {key}");
                            break;
                        }
                }
            }

            float deltaTime=(float)timer.Elapsed.TotalSeconds;
            timer.Restart();

            if(deltaTime > 0.05f)
            {
                deltaTime=0.05f;
            }

            int windowWidth=800;
            int windowHeight=800;
            unsafe
            {
                sdl.GetWindowSize((Window*)window, ref windowWidth, ref windowHeight);
            }

            if(!gameOver && !paused)
            {
                float moveX=0f;
                float moveY=0f;

                if(keyboardState[(int)KeyCode.W] > 0 || keyboardState[(int)KeyCode.Up] > 0)
                {
                    moveY -= 1f;
                }
                if(keyboardState[(int)KeyCode.S] > 0 || keyboardState[(int)KeyCode.Down] > 0)
                {
                    moveY += 1f;
                }
                if(keyboardState[(int)KeyCode.A] > 0 || keyboardState[(int)KeyCode.Left] > 0)
                {
                    moveX -= 1f;
                }
                if(keyboardState[(int)KeyCode.D] > 0 || keyboardState[(int)KeyCode.Right] > 0)
                {
                    moveX += 1f;
                }

                if(moveX != 0f && moveY != 0f)
                {
                    float diagonalFix=0.7071f;
                    moveX *= diagonalFix;
                    moveY *= diagonalFix;
                }

                float oldPlayerX=player.X;
                float oldPlayerY=player.Y;

                player.X += moveX * player.Speed * deltaTime;
                player.Y += moveY * player.Speed * deltaTime;

                player.X=Clamp(player.X, 0, windowWidth - player.Size);
                player.Y=Clamp(player.Y, 0, windowHeight - player.Size);

                //AI-generated
                bool playerHitWall =walls.Any(wall =>
                    RectsIntersect(
                        player.X, player.Y, player.Size, player.Size,
                        wall.x, wall.y, wall.w, wall.h));
                // end AI-generated
                if (playerHitWall)
                {
                    player.X=oldPlayerX;
                    player.Y=oldPlayerY;
                }

                for(int i=0; i<enemies.Length; i++)
                {
                    float dirX=player.X - enemies[i].X;
                    float dirY=player.Y - enemies[i].Y;

                    float length=MathF.Sqrt(dirX * dirX + dirY * dirY);

                    if(length > 0.001f)
                    {
                        dirX /= length;
                        dirY /= length;
                    }

                    float oldEnemyX=enemies[i].X;
                    float oldEnemyY=enemies[i].Y;

                    
                    float nextEnemyX=enemies[i].X + dirX * enemies[i].SpeedX * deltaTime;
                    float nextEnemyY=enemies[i].Y + dirY * enemies[i].SpeedY * deltaTime;

                    nextEnemyX=Clamp(nextEnemyX, 0, windowWidth - enemies[i].Size);
                    nextEnemyY=Clamp(nextEnemyY, 0, windowHeight - enemies[i].Size);

                    bool hitWall=false;
                    foreach (var wall in walls)
                    {
                        if(RectsIntersect(
                            nextEnemyX, nextEnemyY, enemies[i].Size, enemies[i].Size,
                            wall.x, wall.y, wall.w, wall.h))
                        {
                            hitWall=true;
                            break;
                        }
                    }

                    if(!hitWall)
                    {
                        enemies[i].X=nextEnemyX;
                        enemies[i].Y=nextEnemyY;
                    }
                    else
                    {
                        float nextOnlyX=oldEnemyX + dirX * enemies[i].SpeedX * deltaTime;
                        nextOnlyX=Clamp(nextOnlyX, 0, windowWidth - enemies[i].Size);

                        bool hitWallX=false;
                        foreach (var wall in walls)
                        {
                            if(RectsIntersect(
                                nextOnlyX, oldEnemyY, enemies[i].Size, enemies[i].Size,
                                wall.x, wall.y, wall.w, wall.h))
                            {
                                hitWallX=true;
                                break;
                            }
                        }

                        if(!hitWallX)
                        {
                            enemies[i].X=nextOnlyX;
                            enemies[i].Y=oldEnemyY;
                        }
                        else
                        {

                            float nextOnlyY=oldEnemyY + dirY * enemies[i].SpeedY * deltaTime;
                            nextOnlyY=Clamp(nextOnlyY, 0, windowHeight - enemies[i].Size);

                            bool hitWallY=false;
                            foreach (var wall in walls)
                            {
                                if(RectsIntersect(
                                    oldEnemyX, nextOnlyY, enemies[i].Size, enemies[i].Size,
                                    wall.x, wall.y, wall.w, wall.h))
                                {
                                    hitWallY=true;
                                    break;
                                }
                            }

                            if(!hitWallY)
                            {
                                enemies[i].X=oldEnemyX;
                                enemies[i].Y=nextOnlyY;
                            }
                            else
                            {
                                enemies[i].X=oldEnemyX;
                                enemies[i].Y=oldEnemyY;
                            }
                        }
                    }




                    if(RectsIntersect(
                            player.X, player.Y, player.Size, player.Size,
                            enemies[i].X, enemies[i].Y, enemies[i].Size, enemies[i].Size))
                    {
                        lives--;
                        hurtSound.Play();

                        if(lives <= 0)
                        {
                            gameOver=true;
                        }
                        else
                        {
                            player.X=60f;
                            player.Y=60f;
                        }

                        break;
                    }
                }

                if(RectsIntersect(
                        player.X, player.Y, player.Size, player.Size,
                        treasure.X, treasure.Y, treasure.Size, treasure.Size))
                {
                    score++;
                    if(score > highScore)
                    {
                        highScore=score;
                        HighScoreManager.SaveHighScoreAsync(highScore).GetAwaiter().GetResult();
                    }
                    coinSound.Play();
                    SpawnTreasure(windowWidth, windowHeight);

                    if(score % 3 == 0 && enemies.Length<8)
                    {
                        Array.Resize(ref enemies, enemies.Length + 1);
                        enemies[^1]=CreateEnemy(windowWidth, windowHeight);
                    }
                }
            }
            else
            {
                if(keyboardState[(int)KeyCode.R] > 0)
                {
                    ResetGame(windowWidth, windowHeight);
                }
            }

            unsafe
            {
                var r=(Renderer*)renderer;

                sdl.SetRenderDrawColor(r, 34, 45, 50, 255);
                sdl.RenderClear(r);

                for(int y=0; y<windowHeight; y += 192)
                {
                    for(int x=0; x<windowWidth; x += 192)
                    {
                        Rectangle<int> tileRect=new Rectangle<int>(
                            x,
                            y,
                            192,
                            192
                        );

                        sdl.RenderCopy(r, (Texture*)backgroundTexture, null, &tileRect);
                    }
                }

                sdl.SetRenderDrawColor(r, 110, 90, 60, 255);
                DrawRect(sdl, r, 8, 8, windowWidth - 16, windowHeight - 16);
                DrawRect(sdl, r, 12, 12, windowWidth - 24, windowHeight - 24);

                foreach (var wall in walls)
                {
                    int x=(int)wall.x;
                    int y=(int)wall.y;
                    int w=(int)wall.w;
                    int h=(int)wall.h;

                    sdl.SetRenderDrawColor(r, 20, 20, 25, 255);
                    FillRect(sdl, r, x + 5, y + 5, w, h);

                    sdl.SetRenderDrawColor(r, 85, 85, 95, 255);
                    FillRect(sdl, r, x, y, w, h);

                    sdl.SetRenderDrawColor(r, 150, 150, 165, 255);
                    FillRect(sdl, r, x, y, w, 4);
                    FillRect(sdl, r, x, y, 4, h);

                    sdl.SetRenderDrawColor(r, 45, 45, 55, 255);
                    FillRect(sdl, r, x, y + h - 4, w, 4);
                    FillRect(sdl, r, x + w - 4, y, 4, h);

              
                    sdl.SetRenderDrawColor(r, 60, 60, 70, 255);
                    for(int px=x + 20; px<x + w; px += 35)
                    {
                        sdl.RenderDrawLine(r, px, y + 4, px, y + h - 4);
                    }

                    for(int py=y + 14; py<y + h; py += 18)
                    {
                        sdl.RenderDrawLine(r, x + 4, py, x + w - 4, py);
                    }

                 
                    sdl.SetRenderDrawColor(r, 220, 220, 235, 255);
                    DrawRect(sdl, r, x, y, w, h);
                }
                Rectangle<int> treasureRect=new Rectangle<int>(
                    (int)treasure.X,
                    (int)treasure.Y,
                    (int)treasure.Size,
                    (int)treasure.Size
                );

                sdl.RenderCopy(r, (Texture*)treasureTexture, null, &treasureRect);

                Rectangle<int> playerRect=new Rectangle<int>(
                    (int)player.X,
                    (int)player.Y,
                    (int)player.Size,
                    (int)player.Size
                );

                sdl.RenderCopy(r, (Texture*)playerTexture, null, &playerRect);


                for(int i=0; i<enemies.Length; i++)
                {
                    Rectangle<int> enemyRect=new Rectangle<int>(
                        (int)enemies[i].X,
                        (int)enemies[i].Y,
                        (int)enemies[i].Size,
                        (int)enemies[i].Size
                    );

                    sdl.RenderCopy(r, (Texture*)enemyTexture, null, &enemyRect);
                }

                if(gameOver)
                {
                    sdl.SetRenderDrawColor(r, 0, 0, 0, 180);
                    FillRect(sdl, r, 0, 0, windowWidth, windowHeight);

                    sdl.SetRenderDrawColor(r, 180, 30, 30, 255);
                    FillRect(sdl, r, windowWidth / 2 - 150, windowHeight / 2 - 60, 300, 120);

                    sdl.SetRenderDrawColor(r, 255, 220, 220, 255);
                    DrawRect(sdl, r, windowWidth / 2 - 150, windowHeight / 2 - 60, 300, 120);
                }

                if(paused && !gameOver)
                {
                    sdl.SetRenderDrawColor(r, 0, 0, 0, 160);
                    FillRect(sdl, r, 0, 0, windowWidth, windowHeight);

                    sdl.SetRenderDrawColor(r, 40, 40, 70, 255);
                    FillRect(sdl, r, windowWidth / 2 - 170, windowHeight / 2 - 70, 340, 140);

                    sdl.SetRenderDrawColor(r, 220, 220, 255, 255);
                    DrawRect(sdl, r, windowWidth / 2 - 170, windowHeight / 2 - 70, 340, 140);

                    sdl.SetRenderDrawColor(r, 255, 255, 255, 255);

                    
                    FillRect(sdl, r, windowWidth / 2 - 35, windowHeight / 2 - 35, 20, 70);
                    FillRect(sdl, r, windowWidth / 2 + 15, windowHeight / 2 - 35, 20, 70);
                }
                for(int i=0; i<lives; i++)
                {
                    Rectangle<int> heartRect=new Rectangle<int>(
                        20 + i * 40,
                        20,
                        32,
                        32
                    );

                    sdl.RenderCopy(r, (Texture*)heartTexture, null, &heartRect);
                }

                sdl.RenderPresent(r);
            }

            string title=gameOver
            ? $"The Adventure - GAME OVER - Score: {score} - HighScore: {highScore} - Vieti: {lives} - Apasa R pentru restart"
            : paused
            ? $"The Adventure - PAUZA - Score: {score} - HighScore: {highScore} - Apasa P pentru continuare"
            : $"The Adventure - Treasure Escape - Score: {score} - HighScore: {highScore} - Vieti: {lives} - Enemies: {enemies.Length}";
            unsafe
            {
                sdl.SetWindowTitle((Window*)window, title);
            }

            ++framesRenderedCounter;
        }

        unsafe
        {
            sdl.DestroyTexture((Texture*)backgroundTexture);
            sdl.DestroyRenderer((Renderer*)renderer);
            sdl.DestroyWindow((Window*)window);
        }

        sdl.Quit();
    }



    private static unsafe IntPtr LoadTexture(Sdl sdl, IntPtr renderer, string path)
    {
        if(!File.Exists(path))
        {
            throw new AssetLoadException(path);
        }
        using Image<Rgba32> image=Image.Load<Rgba32>(path);

        var pixels=new byte[image.Width * image.Height * 4];
        image.CopyPixelDataTo(pixels);

        fixed (byte* pixelPtr=pixels)
        {
            IntPtr texture=(IntPtr)sdl.CreateTexture(
                (Renderer*)renderer,
                (uint)PixelFormatEnum.Rgba32,
                (int)TextureAccess.Static,
                image.Width,
                image.Height
            );

            sdl.UpdateTexture(
                (Texture*)texture,
                null,
                pixelPtr,
                image.Width * 4
            );

            return texture;
        }
    }
    private static float Clamp(float value, float min, float max)
    {
        if(value<min) return min;
        if(value > max) return max;
        return value;
    }

    private static bool RectsIntersect(
        float x1, float y1, float w1, float h1,
        float x2, float y2, float w2, float h2)
    {
        return x1<x2 + w2 &&
               x1 + w1 > x2 &&
               y1<y2 + h2 &&
               y1 + h1 > y2;
    }
    private static unsafe void FillRect(Sdl sdl, Renderer* renderer, int x, int y, int w, int h)
    {
        for(int iy=y; iy<y + h; iy++)
        {
            sdl.RenderDrawLine(renderer, x, iy, x + w, iy);
        }
    }

    private static unsafe void DrawRect(Sdl sdl, Renderer* renderer, int x, int y, int w, int h)
    {
        sdl.RenderDrawLine(renderer, x, y, x + w, y);
        sdl.RenderDrawLine(renderer, x, y, x, y + h);
        sdl.RenderDrawLine(renderer, x+ w, y, x + w, y + h);
        sdl.RenderDrawLine(renderer, x, y + h, x + w, y + h);
    }
}