using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ImGuiNET;
using MelonLoader;
using SharpGen.Runtime;
using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;
using MapFlags = Vortice.Direct3D11.MapFlags;

namespace PVZFusionModMenu;

/// <summary>
/// Hooks IDXGISwapChain::Present and ResizeBuffers via COM vtable patching,
/// hooks the game window's WndProc for mouse/keyboard input, and renders Dear ImGui via Vortice.Direct3D11.
/// </summary>
public static unsafe class D3D11ImGuiOverlay
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int PresentDelegate(IntPtr swapChainPtr, uint syncInterval, uint flags);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ResizeBuffersDelegate(IntPtr swapChainPtr, uint bufferCount, uint width, uint height, int newFormat, uint swapChainFlags);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private static IntPtr _swapChainVTable;
    private static IntPtr _origPresentPtr;
    private static IntPtr _origResizePtr;
    private static PresentDelegate? _origPresent;
    private static ResizeBuffersDelegate? _origResize;

    // Keep delegates alive so GC never collects them
    private static PresentDelegate? _presentDetourDelegate;
    private static ResizeBuffersDelegate? _resizeDetourDelegate;
    private static WndProcDelegate? _wndProcDelegate;

    private static IntPtr _hwnd;
    private static IntPtr _origWndProc;
    private static bool _initialized;
    private static bool _imguiCreated;

    private static ID3D11Device? _device;
    private static ID3D11DeviceContext? _context;
    private static ID3D11RenderTargetView? _rtv;
    private static IDXGISwapChain? _swapChain;

    // ImGui D3D11 resources
    private static ID3D11Buffer? _vb;
    private static ID3D11Buffer? _ib;
    private static int _vbSize = 5000;
    private static int _ibSize = 10000;
    private static ID3D11VertexShader? _vs;
    private static ID3D11PixelShader? _ps;
    private static ID3D11InputLayout? _inputLayout;
    private static ID3D11Buffer? _constantBuffer;
    private static ID3D11BlendState? _blendState;
    private static ID3D11RasterizerState? _rasterizerState;
    private static ID3D11DepthStencilState? _depthStencilState;
    private static ID3D11ShaderResourceView? _fontSrv;
    private static ID3D11SamplerState? _fontSampler;

    // Maps ImGui texture IDs (we use the SRV native pointer) to D3D11 SRVs.
    // Populated lazily from Unity Sprite native textures for spawner previews.
    private static readonly ConcurrentDictionary<IntPtr, ID3D11ShaderResourceView> _textures = new();

    public static int RegisteredTextureCount => _textures.Count;

    private static long _lastTimeTicks;

    public static void Install()
    {
        try
        {
            // Create a tiny hidden dummy window to obtain the IDXGISwapChain vtable
            var dummyHwnd = CreateWindowExW(
                0, "STATIC", "PVZFusionDummy", 0,
                0, 0, 100, 100, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

            if (dummyHwnd == IntPtr.Zero)
            {
                MelonLogger.Error("[ImGui] Failed to create dummy window.");
                return;
            }

            try
            {
                var swapDesc = new SwapChainDescription
                {
                    BufferCount = 1,
                    BufferDescription = new ModeDescription(100, 100, new Rational(60, 1), Format.R8G8B8A8_UNorm),
                    BufferUsage = Usage.RenderTargetOutput,
                    OutputWindow = dummyHwnd,
                    SampleDescription = new SampleDescription(1, 0),
                    Windowed = true,
                    SwapEffect = SwapEffect.Discard
                };

                var hr = D3D11.D3D11CreateDeviceAndSwapChain(
                    null,
                    DriverType.Hardware,
                    DeviceCreationFlags.None,
                    new[] { FeatureLevel.Level_11_0, FeatureLevel.Level_10_1 },
                    swapDesc,
                    out var dummySwapChain,
                    out var dummyDevice,
                    out _,
                    out var dummyContext);

                if (hr.Failure || dummySwapChain == null)
                {
                    MelonLogger.Error($"[ImGui] D3D11CreateDeviceAndSwapChain failed: {hr}");
                    return;
                }

                _swapChainVTable = *(IntPtr*)dummySwapChain.NativePointer;
                _origPresentPtr = *((IntPtr*)_swapChainVTable + 8);
                _origResizePtr = *((IntPtr*)_swapChainVTable + 13);

                _origPresent = Marshal.GetDelegateForFunctionPointer<PresentDelegate>(_origPresentPtr);
                _origResize = Marshal.GetDelegateForFunctionPointer<ResizeBuffersDelegate>(_origResizePtr);

                dummyContext?.Dispose();
                dummyDevice?.Dispose();
                dummySwapChain.Dispose();

                _presentDetourDelegate = PresentHook;
                _resizeDetourDelegate = ResizeBuffersHook;

                PatchVTableEntry(_swapChainVTable, 8, Marshal.GetFunctionPointerForDelegate(_presentDetourDelegate));
                PatchVTableEntry(_swapChainVTable, 13, Marshal.GetFunctionPointerForDelegate(_resizeDetourDelegate));

                MelonLogger.Msg("[ImGui] DX11 SwapChain vtable hooked successfully.");
            }
            finally
            {
                DestroyWindow(dummyHwnd);
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Error($"[ImGui] Install failed: {ex}");
        }
    }

    public static void Uninstall()
    {
        try
        {
            if (_swapChainVTable != IntPtr.Zero)
            {
                if (_origPresentPtr != IntPtr.Zero)
                    PatchVTableEntry(_swapChainVTable, 8, _origPresentPtr);
                if (_origResizePtr != IntPtr.Zero)
                    PatchVTableEntry(_swapChainVTable, 13, _origResizePtr);
            }

            if (_hwnd != IntPtr.Zero && _origWndProc != IntPtr.Zero)
            {
                SetWindowLongPtrW(_hwnd, GWLP_WNDPROC, _origWndProc);
                _origWndProc = IntPtr.Zero;
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Error($"[ImGui] Uninstall error: {ex}");
        }
    }

    private static void PatchVTableEntry(IntPtr vtable, int index, IntPtr newFn)
    {
        var slot = (IntPtr*)vtable + index;
        VirtualProtect((IntPtr)slot, (UIntPtr)IntPtr.Size, PAGE_EXECUTE_READWRITE, out uint oldProtect);
        *slot = newFn;
        VirtualProtect((IntPtr)slot, (UIntPtr)IntPtr.Size, oldProtect, out _);
    }

    private static int PresentHook(IntPtr swapChainPtr, uint syncInterval, uint flags)
    {
        try
        {
            if (!_initialized)
            {
                InitD3D11(swapChainPtr);
            }

            if (_initialized && _device != null && _context != null && _rtv != null)
            {
                RenderImGuiFrame();
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Error($"[ImGui] PresentHook error: {ex}");
        }

        return _origPresent!(swapChainPtr, syncInterval, flags);
    }

    private static int ResizeBuffersHook(IntPtr swapChainPtr, uint bufferCount, uint width, uint height, int newFormat, uint swapChainFlags)
    {
        _rtv?.Dispose();
        _rtv = null;

        int hr = _origResize!(swapChainPtr, bufferCount, width, height, newFormat, swapChainFlags);

        if (_initialized && _swapChain != null && _device != null)
        {
            CreateRenderTargetView();
        }

        return hr;
    }

    private static void InitD3D11(IntPtr swapChainPtr)
    {
        _swapChain = new IDXGISwapChain(swapChainPtr);
        _swapChain.AddRef(); // Borrowed from Unity, keep ref

        using var dxgiDevice = _swapChain.GetDevice<IDXGIDevice>();
        _device = dxgiDevice.QueryInterface<ID3D11Device>();
        _context = _device.ImmediateContext;
        _hwnd = _swapChain.Description.OutputWindow;

        CreateRenderTargetView();

        if (!_imguiCreated)
        {
            ImGui.CreateContext();
            var io = ImGui.GetIO();
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;
            ModMenuUI.ApplyStyle();
            CreateImGuiDeviceObjects();
            _imguiCreated = true;
        }

        if (_hwnd != IntPtr.Zero && _origWndProc == IntPtr.Zero)
        {
            _wndProcDelegate = WndProcHook;
            _origWndProc = SetWindowLongPtrW(_hwnd, GWLP_WNDPROC, Marshal.GetFunctionPointerForDelegate(_wndProcDelegate));
        }

        _lastTimeTicks = DateTime.UtcNow.Ticks;
        _initialized = true;
        MelonLogger.Msg($"[ImGui] Initialized D3D11 overlay on HWND 0x{_hwnd.ToInt64():X}");
    }

    private static void CreateRenderTargetView()
    {
        using var backBuffer = _swapChain!.GetBuffer<ID3D11Texture2D>(0);
        _rtv = _device!.CreateRenderTargetView(backBuffer);
    }

    private static void RenderImGuiFrame()
    {
        var io = ImGui.GetIO();

        // Delta time
        long now = DateTime.UtcNow.Ticks;
        float dt = (float)(now - _lastTimeTicks) / TimeSpan.TicksPerSecond;
        _lastTimeTicks = now;
        io.DeltaTime = dt > 0f && dt < 0.5f ? dt : 1f / 60f;

        // Display size from client rect
        GetClientRect(_hwnd, out var rect);
        io.DisplaySize = new Vector2(Math.Max(1, rect.Right - rect.Left), Math.Max(1, rect.Bottom - rect.Top));
        io.MouseDrawCursor = ModState.MenuOpen;

        if (ModState.StyleDirty)
        {
            ModMenuUI.ApplyStyle();
            ModState.StyleDirty = false;
        }
        io.FontGlobalScale = ModState.FontScale;

        ImGui.NewFrame();

        if (ModState.MenuOpen)
        {
            ModMenuUI.Draw();
        }

        ImGui.Render();
        RenderDrawData(ImGui.GetDrawData());
    }

    private static void RenderDrawData(ImDrawDataPtr drawData)
    {
        if (drawData.DisplaySize.X <= 0.0f || drawData.DisplaySize.Y <= 0.0f || drawData.CmdListsCount == 0)
            return;

        var ctx = _context!;
        var dev = _device!;

        // Grow vertex/index buffers if needed
        if (_vb == null || _vbSize < drawData.TotalVtxCount)
        {
            _vb?.Dispose();
            _vbSize = drawData.TotalVtxCount + 5000;
            _vb = dev.CreateBuffer(new BufferDescription(
                _vbSize * sizeof(ImDrawVert),
                BindFlags.VertexBuffer,
                ResourceUsage.Dynamic,
                CpuAccessFlags.Write));
        }

        if (_ib == null || _ibSize < drawData.TotalIdxCount)
        {
            _ib?.Dispose();
            _ibSize = drawData.TotalIdxCount + 10000;
            _ib = dev.CreateBuffer(new BufferDescription(
                _ibSize * sizeof(ushort),
                BindFlags.IndexBuffer,
                ResourceUsage.Dynamic,
                CpuAccessFlags.Write));
        }

        // Upload vertex and index data
        var vtxMapped = ctx.Map(_vb, 0, MapMode.WriteDiscard, MapFlags.None);
        var idxMapped = ctx.Map(_ib, 0, MapMode.WriteDiscard, MapFlags.None);
        var vtxDst = (ImDrawVert*)vtxMapped.DataPointer;
        var idxDst = (ushort*)idxMapped.DataPointer;

        for (int n = 0; n < drawData.CmdListsCount; n++)
        {
            var cmdList = drawData.CmdLists[n];
            Buffer.MemoryCopy((void*)cmdList.VtxBuffer.Data, vtxDst, cmdList.VtxBuffer.Size * sizeof(ImDrawVert), cmdList.VtxBuffer.Size * sizeof(ImDrawVert));
            Buffer.MemoryCopy((void*)cmdList.IdxBuffer.Data, idxDst, cmdList.IdxBuffer.Size * sizeof(ushort), cmdList.IdxBuffer.Size * sizeof(ushort));
            vtxDst += cmdList.VtxBuffer.Size;
            idxDst += cmdList.IdxBuffer.Size;
        }

        ctx.Unmap(_vb, 0);
        ctx.Unmap(_ib, 0);

        // Update orthographic projection matrix in constant buffer
        float L = drawData.DisplayPos.X;
        float R = drawData.DisplayPos.X + drawData.DisplaySize.X;
        float T = drawData.DisplayPos.Y;
        float B = drawData.DisplayPos.Y + drawData.DisplaySize.Y;
        var mvp = new Matrix4x4(
            2.0f / (R - L), 0.0f, 0.0f, 0.0f,
            0.0f, 2.0f / (T - B), 0.0f, 0.0f,
            0.0f, 0.0f, 0.5f, 0.0f,
            (R + L) / (L - R), (T + B) / (B - T), 0.5f, 1.0f);

        var cbMapped = ctx.Map(_constantBuffer!, 0, MapMode.WriteDiscard, MapFlags.None);
        *(Matrix4x4*)cbMapped.DataPointer = mvp;
        ctx.Unmap(_constantBuffer!, 0);

        // Setup render state
        ctx.OMSetRenderTargets(_rtv!);
        ctx.RSSetViewport(new Viewport(0, 0, drawData.DisplaySize.X, drawData.DisplaySize.Y, 0.0f, 1.0f));

        int stride = sizeof(ImDrawVert);
        int offset = 0;
        ctx.IASetInputLayout(_inputLayout!);
        ctx.IASetVertexBuffers(0, 1, new[] { _vb }, new[] { stride }, new[] { offset });
        ctx.IASetIndexBuffer(_ib, Format.R16_UInt, 0);
        ctx.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
        ctx.VSSetShader(_vs!);
        ctx.VSSetConstantBuffer(0, _constantBuffer!);
        ctx.PSSetShader(_ps!);
        ctx.PSSetSampler(0, _fontSampler!);
        ctx.OMSetBlendState(_blendState!, null, 0xFFFFFFFFu);
        ctx.OMSetDepthStencilState(_depthStencilState!, 0);
        ctx.RSSetState(_rasterizerState!);

        // Render command lists
        int globalIdxOffset = 0;
        int globalVtxOffset = 0;
        var clipOff = drawData.DisplayPos;

        for (int n = 0; n < drawData.CmdListsCount; n++)
        {
            var cmdList = drawData.CmdLists[n];
            for (int cmdIdx = 0; cmdIdx < cmdList.CmdBuffer.Size; cmdIdx++)
            {
                var pcmd = cmdList.CmdBuffer[cmdIdx];
                if (pcmd.UserCallback != IntPtr.Zero)
                    continue;

                int left = (int)(pcmd.ClipRect.X - clipOff.X);
                int top = (int)(pcmd.ClipRect.Y - clipOff.Y);
                int right = (int)(pcmd.ClipRect.Z - clipOff.X);
                int bottom = (int)(pcmd.ClipRect.W - clipOff.Y);

                if (right <= left || bottom <= top)
                    continue;

                ctx.RSSetScissorRect(left, top, right, bottom);

                if (pcmd.TextureId != IntPtr.Zero)
                {
                    if (_textures.TryGetValue(pcmd.TextureId, out var srv) && srv != null)
                        ctx.PSSetShaderResource(0, srv);
                    else
                        ctx.PSSetShaderResource(0, _fontSrv!);
                }

                ctx.DrawIndexed((int)pcmd.ElemCount, (int)pcmd.IdxOffset + globalIdxOffset, (int)pcmd.VtxOffset + globalVtxOffset);
            }
            globalIdxOffset += cmdList.IdxBuffer.Size;
            globalVtxOffset += cmdList.VtxBuffer.Size;
        }
    }

    /// <summary>
    /// Creates (and caches) a D3D11 shader resource view for a Unity native texture
    /// pointer. Returns an ImGui texture ID (the Unity native texture pointer, which
    /// is also the cache key) or IntPtr.Zero when the device is not ready.
    /// </summary>
    public static IntPtr GetOrCreateTexture(IntPtr nativeTexturePtr)
    {
        if (nativeTexturePtr == IntPtr.Zero || _device == null)
            return IntPtr.Zero;

        if (_textures.TryGetValue(nativeTexturePtr, out var existing) && existing != null)
            return nativeTexturePtr;

        try
        {
            // ComObject(IntPtr) does NOT AddRef, so take our own reference before
            // wrapping Unity's borrowed texture pointer, then release it after the
            // SRV has taken its own reference.
            var texture = new ID3D11Texture2D(nativeTexturePtr);
            texture.AddRef();
            var srv = _device.CreateShaderResourceView(texture);
            texture.Release();
            GC.SuppressFinalize(texture);

            if (_textures.TryAdd(nativeTexturePtr, srv))
                return nativeTexturePtr;

            srv.Dispose();
            if (_textures.TryGetValue(nativeTexturePtr, out var raced) && raced != null)
                return nativeTexturePtr;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[ImGui] Failed to create sprite texture: {ex.Message}");
        }

        return IntPtr.Zero;
    }

    public static void ClearTextureCache()
    {
        foreach (var kv in _textures)
        {
            if (kv.Value != null && kv.Value != _fontSrv)
                kv.Value.Dispose();
        }
        _textures.Clear();
        if (_fontSrv != null)
            _textures[_fontSrv.NativePointer] = _fontSrv;
    }

    private static void CreateImGuiDeviceObjects()
    {
        var dev = _device!;

        const string vsCode = @"
cbuffer vertexBuffer : register(b0)
{
    float4x4 ProjectionMatrix;
};
struct VS_INPUT
{
    float2 pos : POSITION;
    float4 col : COLOR0;
    float2 uv  : TEXCOORD0;
};
struct PS_INPUT
{
    float4 pos : SV_POSITION;
    float4 col : COLOR0;
    float2 uv  : TEXCOORD0;
};
PS_INPUT main(VS_INPUT input)
{
    PS_INPUT output;
    output.pos = mul(ProjectionMatrix, float4(input.pos.xy, 0.f, 1.f));
    output.col = input.col;
    output.uv  = input.uv;
    return output;
}";

        const string psCode = @"
struct PS_INPUT
{
    float4 pos : SV_POSITION;
    float4 col : COLOR0;
    float2 uv  : TEXCOORD0;
};
sampler sampler0;
Texture2D texture0;
float4 main(PS_INPUT input) : SV_Target
{
    return input.col * texture0.Sample(sampler0, input.uv);
}";

        var vsBlob = Compiler.Compile(vsCode, "main", "imgui_vs.hlsl", "vs_4_0");
        var psBlob = Compiler.Compile(psCode, "main", "imgui_ps.hlsl", "ps_4_0");

        _vs = dev.CreateVertexShader(vsBlob.Span);
        _ps = dev.CreatePixelShader(psBlob.Span);

        var layout = new[]
        {
            new InputElementDescription("POSITION", 0, Format.R32G32_Float, 0, 0),
            new InputElementDescription("TEXCOORD", 0, Format.R32G32_Float, 8, 0),
            new InputElementDescription("COLOR", 0, Format.R8G8B8A8_UNorm, 16, 0),
        };
        _inputLayout = dev.CreateInputLayout(layout, vsBlob.Span);

        _constantBuffer = dev.CreateBuffer(new BufferDescription(
            sizeof(Matrix4x4),
            BindFlags.ConstantBuffer,
            ResourceUsage.Dynamic,
            CpuAccessFlags.Write));

        var blendDesc = new BlendDescription(Blend.SourceAlpha, Blend.InverseSourceAlpha, Blend.One, Blend.InverseSourceAlpha);
        _blendState = dev.CreateBlendState(blendDesc);

        var rastDesc = new RasterizerDescription(CullMode.None, FillMode.Solid)
        {
            ScissorEnable = true,
            DepthClipEnable = true
        };
        _rasterizerState = dev.CreateRasterizerState(rastDesc);

        var depthDesc = new DepthStencilDescription(false, DepthWriteMask.Zero, ComparisonFunction.Always);
        _depthStencilState = dev.CreateDepthStencilState(depthDesc);

        // Font texture
        var io = ImGui.GetIO();
        io.Fonts.AddFontDefault();
        io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int width, out int height, out int bytesPerPixel);

        var texDesc = new Texture2DDescription(
            Format.R8G8B8A8_UNorm,
            width,
            height,
            1, 1,
            BindFlags.ShaderResource,
            ResourceUsage.Default);

        var initData = new SubresourceData(pixels, width * bytesPerPixel);
        using var fontTex = dev.CreateTexture2D(texDesc, new[] { initData });
        _fontSrv = dev.CreateShaderResourceView(fontTex);
        io.Fonts.SetTexID(_fontSrv.NativePointer);
        _textures[_fontSrv.NativePointer] = _fontSrv;

        var samplerDesc = new SamplerDescription(
            Filter.MinMagMipLinear,
            TextureAddressMode.Wrap,
            TextureAddressMode.Wrap,
            TextureAddressMode.Wrap,
            0f, 0, ComparisonFunction.Always, 0f, 0f);
        _fontSampler = dev.CreateSamplerState(samplerDesc);
    }

    private static IntPtr WndProcHook(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
        {
            int vk = (int)wParam;
            bool isRepeat = (lParam.ToInt64() & (1L << 30)) != 0;

            if (!isRepeat)
            {
                // Interactive key rebind mode
                if (ModState.RebindingKeyTarget != null)
                {
                    if (vk != 0x1B) // ESC cancels rebind
                    {
                        ModState.SetKeybind(ModState.RebindingKeyTarget, vk);
                        ModState.StatusMessage = $"Rebound {ModState.RebindingKeyTarget} to {ModState.GetKeyName(vk)}.";
                    }
                    ModState.RebindingKeyTarget = null;
                    return IntPtr.Zero;
                }

                // Menu toggle
                if (vk == ModState.KeyToggleMenu || vk == ModState.KeyToggleMenuAlt)
                {
                    ModState.MenuOpen = !ModState.MenuOpen;
                    return IntPtr.Zero;
                }

                // Global hotkeys (ignore when typing into an ImGui text input)
                bool typing = ModState.MenuOpen && _imguiCreated && ImGui.GetIO().WantTextInput;
                if (!typing)
                {
                    if (ModState.SpawnAtMouseHotkey && vk == ModState.KeySpawnPlant)
                    {
                        ModState.MainThreadActions.Enqueue(GameCheats.SpawnPatternAtMouse);
                    }
                    else if (vk == ModState.KeySpawnZombie)
                    {
                        ModState.MainThreadActions.Enqueue(GameCheats.SpawnZombieAtMouse);
                    }
                    else if (vk == ModState.KeyKillAllZombies)
                    {
                        ModState.MainThreadActions.Enqueue(GameCheats.KillAllZombies);
                    }
                    else if (vk == ModState.KeyNukeAtMouse)
                    {
                        ModState.MainThreadActions.Enqueue(GameCheats.NukeAtMouse);
                    }
                    else if (vk == ModState.KeyFreezeZombies)
                    {
                        ModState.FreezeAllZombies = !ModState.FreezeAllZombies;
                        ModState.StatusMessage = $"Freeze Zombies: {(ModState.FreezeAllZombies ? "ON" : "OFF")}";
                    }
                    else if (vk == ModState.KeyInstantWin)
                    {
                        ModState.MainThreadActions.Enqueue(GameCheats.FinishCurrentGame);
                    }
                    else if (vk == ModState.KeySpeedToggle)
                    {
                        ModState.GameSpeed = Math.Abs(ModState.GameSpeed - 1.0f) < 0.05f ? ModState.FastSpeedPreset : 1.0f;
                        ModState.StatusMessage = $"Game Speed: {ModState.GameSpeed:F1}x";
                    }
                    else if (vk == ModState.KeyInsaneFireRate)
                    {
                        ModState.InsaneFireRate = !ModState.InsaneFireRate;
                        ModState.StatusMessage = $"Insane Fire Rate: {(ModState.InsaneFireRate ? "ON" : "OFF")}";
                    }
                    else if (vk == ModState.KeyAutoKill)
                    {
                        ModState.AutoKillZombies = !ModState.AutoKillZombies;
                        ModState.StatusMessage = $"Auto-Kill Zombies: {(ModState.AutoKillZombies ? "ON" : "OFF")}";
                    }
                    else if (vk == ModState.KeyNextWave)
                    {
                        ModState.MainThreadActions.Enqueue(GameCheats.TriggerNextWave);
                    }
                }
            }
        }

        if (ModState.MenuOpen && _imguiCreated)
        {
            var io = ImGui.GetIO();
            HandleImGuiInput(io, msg, wParam, lParam);

            if (io.WantCaptureMouse && IsMouseMessage(msg))
                return IntPtr.Zero;

            if (io.WantCaptureKeyboard && IsKeyboardMessage(msg))
                return IntPtr.Zero;
        }

        return CallWindowProcW(_origWndProc, hWnd, msg, wParam, lParam);
    }

    private static void HandleImGuiInput(ImGuiIOPtr io, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WM_MOUSEMOVE:
                io.AddMousePosEvent((short)(lParam.ToInt64() & 0xFFFF), (short)((lParam.ToInt64() >> 16) & 0xFFFF));
                break;
            case WM_LBUTTONDOWN:
            case WM_LBUTTONDBLCLK:
                io.AddMouseButtonEvent(0, true);
                break;
            case WM_LBUTTONUP:
                io.AddMouseButtonEvent(0, false);
                break;
            case WM_RBUTTONDOWN:
            case WM_RBUTTONDBLCLK:
                io.AddMouseButtonEvent(1, true);
                break;
            case WM_RBUTTONUP:
                io.AddMouseButtonEvent(1, false);
                break;
            case WM_MBUTTONDOWN:
            case WM_MBUTTONDBLCLK:
                io.AddMouseButtonEvent(2, true);
                break;
            case WM_MBUTTONUP:
                io.AddMouseButtonEvent(2, false);
                break;
            case WM_MOUSEWHEEL:
                short wheel = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
                io.AddMouseWheelEvent(0.0f, wheel / 120.0f);
                break;
            case WM_CHAR:
                io.AddInputCharacter((uint)wParam.ToInt64());
                break;
            case WM_KEYDOWN:
            case WM_SYSKEYDOWN:
            case WM_KEYUP:
            case WM_SYSKEYUP:
                bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
                var key = VirtualKeyToImGuiKey((int)wParam);
                if (key != ImGuiKey.None)
                    io.AddKeyEvent(key, down);
                io.AddKeyEvent(ImGuiKey.ModCtrl, (GetKeyState(VK_CONTROL) & 0x8000) != 0);
                io.AddKeyEvent(ImGuiKey.ModShift, (GetKeyState(VK_SHIFT) & 0x8000) != 0);
                io.AddKeyEvent(ImGuiKey.ModAlt, (GetKeyState(VK_MENU) & 0x8000) != 0);
                break;
        }
    }

    private static bool IsMouseMessage(uint msg) =>
        msg is WM_MOUSEMOVE or WM_LBUTTONDOWN or WM_LBUTTONUP or WM_LBUTTONDBLCLK
            or WM_RBUTTONDOWN or WM_RBUTTONUP or WM_RBUTTONDBLCLK
            or WM_MBUTTONDOWN or WM_MBUTTONUP or WM_MBUTTONDBLCLK or WM_MOUSEWHEEL;

    private static bool IsKeyboardMessage(uint msg) =>
        msg is WM_KEYDOWN or WM_KEYUP or WM_SYSKEYDOWN or WM_SYSKEYUP or WM_CHAR;

    private static ImGuiKey VirtualKeyToImGuiKey(int vk) => vk switch
    {
        0x08 => ImGuiKey.Backspace,
        0x09 => ImGuiKey.Tab,
        0x0D => ImGuiKey.Enter,
        0x1B => ImGuiKey.Escape,
        0x20 => ImGuiKey.Space,
        0x21 => ImGuiKey.PageUp,
        0x22 => ImGuiKey.PageDown,
        0x23 => ImGuiKey.End,
        0x24 => ImGuiKey.Home,
        0x25 => ImGuiKey.LeftArrow,
        0x26 => ImGuiKey.UpArrow,
        0x27 => ImGuiKey.RightArrow,
        0x28 => ImGuiKey.DownArrow,
        0x2D => ImGuiKey.Insert,
        0x2E => ImGuiKey.Delete,
        >= 0x30 and <= 0x39 => (ImGuiKey)((int)ImGuiKey._0 + (vk - 0x30)),
        >= 0x41 and <= 0x5A => (ImGuiKey)((int)ImGuiKey.A + (vk - 0x41)),
        >= 0x70 and <= 0x7B => (ImGuiKey)((int)ImGuiKey.F1 + (vk - 0x70)),
        _ => ImGuiKey.None
    };

    private const int GWLP_WNDPROC = -4;
    private const uint PAGE_EXECUTE_READWRITE = 0x40;
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_KEYUP = 0x0101;
    private const uint WM_CHAR = 0x0102;
    private const uint WM_SYSKEYDOWN = 0x0104;
    private const uint WM_SYSKEYUP = 0x0105;
    private const uint WM_MOUSEMOVE = 0x0200;
    private const uint WM_LBUTTONDOWN = 0x0201;
    private const uint WM_LBUTTONUP = 0x0202;
    private const uint WM_LBUTTONDBLCLK = 0x0203;
    private const uint WM_RBUTTONDOWN = 0x0204;
    private const uint WM_RBUTTONUP = 0x0205;
    private const uint WM_RBUTTONDBLCLK = 0x0206;
    private const uint WM_MBUTTONDOWN = 0x0207;
    private const uint WM_MBUTTONUP = 0x0208;
    private const uint WM_MBUTTONDBLCLK = 0x0209;
    private const uint WM_MOUSEWHEEL = 0x020A;
    private const int VK_SHIFT = 0x10;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12;
    private const int VK_INSERT = 0x2D;
    private const int VK_F1 = 0x70;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool VirtualProtect(IntPtr lpAddress, UIntPtr dwSize, uint flNewProtect, out uint lpflOldProtect);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowExW(
        uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
        int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtrW(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "CallWindowProcW")]
    private static extern IntPtr CallWindowProcW(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);
}
