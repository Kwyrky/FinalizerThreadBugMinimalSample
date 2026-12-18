
using System;
using System.Threading;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace FinalizerThreadBugMinimalSample;

public class Game1 : Game
{
    private readonly GraphicsDeviceManager graphics;

    private Thread garbageCollectorThread;

    private volatile bool running;

    private Texture2D displayTexture;
    private SpriteBatch spriteBatch;

    private int frameCounter;
    private int batchCounter;

    private int createdResourceCount;
    private int gcCycleCount;

    public Game1()
    {
        graphics = new GraphicsDeviceManager(this);

        graphics.PreferredBackBufferWidth = 1280;
        graphics.PreferredBackBufferHeight = 720;
        graphics.SynchronizeWithVerticalRetrace = false;
        graphics.HardwareModeSwitch = false;

        IsFixedTimeStep = false;
        IsMouseVisible = true;

        Window.Title = "Finalizer Thread Bug Minimal Sample";

        Content.RootDirectory = "Content";
    }

    protected override void Initialize()
    {
        base.Initialize();

        running = true;

        garbageCollectorThread = new Thread(GarbageCollectorWorker)
        {
            IsBackground = true,
            Name = "Garbage Collection Stress Worker"
        };

        garbageCollectorThread.Start();
    }

    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);

        displayTexture = new Texture2D(
            GraphicsDevice,
            32,
            32);

        var pixels = new Color[32 * 32];

        for (var y = 0; y < 32; y++)
        {
            for (var x = 0; x < 32; x++)
            {
                pixels[y * 32 + x] =
                    ((x / 4 + y / 4) % 2 == 0)
                        ? Color.CornflowerBlue
                        : Color.White;
            }
        }

        displayTexture.SetData(pixels);
    }

    protected override void Update(GameTime gameTime)
    {
        if (Keyboard.GetState().IsKeyDown(Keys.Escape) ||
            GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            Exit();
        }

        frameCounter++;

        // Create a new batch every 30 frames.
        if (frameCounter % 30 == 0)
        {
            CreateResourceBatch();
            batchCounter++;
        }

        if (frameCounter % 120 == 0)
        {
            Window.Title =
                $"Finalizer Thread Bug Minimal Sample | " +
                $"Batches: {batchCounter} | " +
                $"Resources: {createdResourceCount} | " +
                $"GC cycles: {gcCycleCount}";
        }

        base.Update(gameTime);
    }

    private void CreateResourceBatch()
    {
        CreateTextures();
        CreateBuffers();
        CreateEffectsAndStates();
    }

    private void CreateTextures()
    {
        var device = GraphicsDevice;

        // Texture2D
        var texture = new Texture2D(
            device,
            128,
            128,
            false,
            SurfaceFormat.Color);

        var pixels = new Color[128 * 128];

        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color(
                i % 255,
                (i / 128) % 255,
                128);
        }

        texture.SetData(pixels);

        // TextureCube
        var cubeTexture = new TextureCube(
            device,
            32,
            false,
            SurfaceFormat.Color);

        var cubePixels = new Color[32 * 32];

        Array.Fill(cubePixels, Color.CornflowerBlue);

        for (var face = 0; face < 6; face++)
        {
            cubeTexture.SetData(
                (CubeMapFace)face,
                cubePixels);
        }

        // RenderTarget2D
        var renderTarget = new RenderTarget2D(
            device,
            256,
            256,
            false,
            SurfaceFormat.Color,
            DepthFormat.Depth24);

        device.SetRenderTarget(renderTarget);
        device.Clear(Color.DarkSlateBlue);
        device.SetRenderTarget(null);

        Interlocked.Add(ref createdResourceCount, 3);
    }

    private void CreateBuffers()
    {
        var device = GraphicsDevice;

        var vertices = new[]
        {
            new VertexPositionColor(
                new Vector3(-1, -1, 0),
                Color.Red),

            new VertexPositionColor(
                new Vector3(0, 1, 0),
                Color.Green),

            new VertexPositionColor(
                new Vector3(1, -1, 0),
                Color.Blue)
        };

        // VertexBuffer
        var vertexBuffer = new VertexBuffer(
            device,
            typeof(VertexPositionColor),
            vertices.Length,
            BufferUsage.WriteOnly);

        vertexBuffer.SetData(vertices);

        // DynamicVertexBuffer
        var dynamicVertexBuffer = new DynamicVertexBuffer(
            device,
            typeof(VertexPositionColor),
            vertices.Length,
            BufferUsage.WriteOnly);

        dynamicVertexBuffer.SetData(
            vertices,
            0,
            vertices.Length,
            SetDataOptions.Discard);

        // IndexBuffer
        var indices = new short[] { 0, 1, 2 };

        var indexBuffer = new IndexBuffer(
            device,
            IndexElementSize.SixteenBits,
            indices.Length,
            BufferUsage.WriteOnly);

        indexBuffer.SetData(indices);

        Interlocked.Add(ref createdResourceCount, 3);
    }

    private void CreateEffectsAndStates()
    {
        var device = GraphicsDevice;

        // BasicEffect exercises shader and constant-buffer handling.
        var effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            LightingEnabled = false,
            TextureEnabled = false,

            World = Matrix.Identity,

            View = Matrix.CreateLookAt(
                new Vector3(0, 0, 3),
                Vector3.Zero,
                Vector3.Up),

            Projection = Matrix.CreatePerspectiveFieldOfView(
                MathHelper.PiOver4,
                1.0f,
                0.1f,
                100.0f)
        };

        var vertices = new[]
        {
            new VertexPositionColor(
                new Vector3(-1, -1, 0),
                Color.Red),

            new VertexPositionColor(
                new Vector3(0, 1, 0),
                Color.Green),

            new VertexPositionColor(
                new Vector3(1, -1, 0),
                Color.Blue)
        };

        var vertexBuffer = new VertexBuffer(
            device,
            typeof(VertexPositionColor),
            vertices.Length,
            BufferUsage.WriteOnly);

        vertexBuffer.SetData(vertices);

        var indices = new short[] { 0, 1, 2 };

        var indexBuffer = new IndexBuffer(
            device,
            IndexElementSize.SixteenBits,
            indices.Length,
            BufferUsage.WriteOnly);

        indexBuffer.SetData(indices);

        device.SetVertexBuffer(vertexBuffer);
        device.Indices = indexBuffer;

        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();

            device.DrawIndexedPrimitives(
                PrimitiveType.TriangleList,
                0,
                0,
                1);
        }

        // BlendState
        var blendState = new BlendState
        {
            ColorSourceBlend = Blend.SourceAlpha,
            ColorDestinationBlend = Blend.InverseSourceAlpha
        };

        // RasterizerState
        var rasterizerState = new RasterizerState
        {
            CullMode = CullMode.None,
            FillMode = FillMode.Solid
        };

        // DepthStencilState
        var depthStencilState = new DepthStencilState
        {
            DepthBufferEnable = true,
            DepthBufferWriteEnable = true
        };

        // SamplerState
        var samplerState = new SamplerState
        {
            Filter = TextureFilter.Linear,
            AddressU = TextureAddressMode.Clamp,
            AddressV = TextureAddressMode.Clamp
        };

        device.BlendState = blendState;
        device.RasterizerState = rasterizerState;
        device.DepthStencilState = depthStencilState;
        device.SamplerStates[0] = samplerState;

        // Restore default states.
        device.BlendState = BlendState.Opaque;
        device.RasterizerState = RasterizerState.CullCounterClockwise;
        device.DepthStencilState = DepthStencilState.Default;
        device.SamplerStates[0] = SamplerState.LinearClamp;

        // Release references to the bound resources.
        device.SetVertexBuffer(null);
        device.Indices = null;

        Interlocked.Add(ref createdResourceCount, 6);
    }

    private void GarbageCollectorWorker()
    {
        while (running)
        {
            Thread.Sleep(250);

            if (!running)
                break;

            try
            {
                GC.Collect(
                    GC.MaxGeneration,
                    GCCollectionMode.Forced,
                    true,
                    false);

                GC.WaitForPendingFinalizers();

                Interlocked.Increment(ref gcCycleCount);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(exception);
            }
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);

        spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.Opaque,
            SamplerState.PointClamp,
            DepthStencilState.None,
            RasterizerState.CullNone);

        spriteBatch.Draw(
            displayTexture,
            new Rectangle(40, 40, 256, 256),
            Color.White);

        spriteBatch.End();

        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        running = false;

        if (garbageCollectorThread != null &&
            garbageCollectorThread.IsAlive)
        {
            garbageCollectorThread.Join();
        }

        if (disposing)
        {
            spriteBatch?.Dispose();
            displayTexture?.Dispose();
        }

        base.Dispose(disposing);
    }
}
