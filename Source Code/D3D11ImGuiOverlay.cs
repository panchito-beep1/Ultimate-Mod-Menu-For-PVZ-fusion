using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ImGuiNET;
using MelonLoader;
using SharpGen.Runtime;
using Vortice.D3DCompiler;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Mathematics;

namespace PVZFusionModMenu;

public static class D3D11ImGuiOverlay
{
	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int PresentDelegate(IntPtr swapChainPtr, uint syncInterval, uint flags);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int ResizeBuffersDelegate(IntPtr swapChainPtr, uint bufferCount, uint width, uint height, int newFormat, uint swapChainFlags);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

	private struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	private static IntPtr _swapChainVTable;

	private static IntPtr _origPresentPtr;

	private static IntPtr _origResizePtr;

	private static PresentDelegate? _origPresent;

	private static ResizeBuffersDelegate? _origResize;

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

	private static readonly ConcurrentDictionary<IntPtr, ID3D11ShaderResourceView> _textures = new ConcurrentDictionary<IntPtr, ID3D11ShaderResourceView>();

	// Set from the game thread on a scene change; consumed on the render thread inside
	// RenderImGuiFrame() before anything is drawn, so SRVs are never disposed while in use.
	private static volatile bool _clearTextureCachePending;

	private static long _lastTimeTicks;

	private const int GWLP_WNDPROC = -4;

	private const uint PAGE_EXECUTE_READWRITE = 64u;

	private const uint WM_KEYDOWN = 256u;

	private const uint WM_KEYUP = 257u;

	private const uint WM_CHAR = 258u;

	private const uint WM_SYSKEYDOWN = 260u;

	private const uint WM_SYSKEYUP = 261u;

	private const uint WM_MOUSEMOVE = 512u;

	private const uint WM_LBUTTONDOWN = 513u;

	private const uint WM_LBUTTONUP = 514u;

	private const uint WM_LBUTTONDBLCLK = 515u;

	private const uint WM_RBUTTONDOWN = 516u;

	private const uint WM_RBUTTONUP = 517u;

	private const uint WM_RBUTTONDBLCLK = 518u;

	private const uint WM_MBUTTONDOWN = 519u;

	private const uint WM_MBUTTONUP = 520u;

	private const uint WM_MBUTTONDBLCLK = 521u;

	private const uint WM_MOUSEWHEEL = 522u;

	private const int VK_SHIFT = 16;

	private const int VK_CONTROL = 17;

	private const int VK_MENU = 18;

	private const int VK_INSERT = 45;

	private const int VK_F1 = 112;

	public static int RegisteredTextureCount => _textures.Count;

	public unsafe static void Install()
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			IntPtr intPtr = CreateWindowExW(0u, "STATIC", "PVZFusionDummy", 0u, 0, 0, 100, 100, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
			if (intPtr == IntPtr.Zero)
			{
				MelonLogger.Error("[ImGui] Failed to create dummy window.");
				return;
			}
			try
			{
				SwapChainDescription value = new SwapChainDescription
				{
					BufferCount = 1,
					BufferDescription = new ModeDescription(100, 100, new Rational(60, 1), (Format)28),
					BufferUsage = (Usage)32,
					OutputWindow = intPtr,
					SampleDescription = new SampleDescription(1, 0),
					Windowed = true,
					SwapEffect = (SwapEffect)0
				};
				IDXGISwapChain val = default;
				ID3D11Device val2 = default;
				FeatureLevel? val3 = default;
				ID3D11DeviceContext val4 = default;
				Result value2 = D3D11.D3D11CreateDeviceAndSwapChain((IDXGIAdapter)null, (DriverType)1, (DeviceCreationFlags)0, new FeatureLevel[2]
				{
					(FeatureLevel)45056,
					(FeatureLevel)41216
				}, value, out val, out val2, out val3, out val4);
				if (value2.Failure || (CppObject)(object)val == (CppObject)null)
				{
					MelonLogger.Error($"[ImGui] D3D11CreateDeviceAndSwapChain failed: {value2}");
					return;
				}
				_swapChainVTable = *(IntPtr*)(void*)((CppObject)val).NativePointer;
				_origPresentPtr = ((IntPtr*)(void*)_swapChainVTable)[8];
				_origResizePtr = ((IntPtr*)(void*)_swapChainVTable)[13];
				_origPresent = Marshal.GetDelegateForFunctionPointer<PresentDelegate>(_origPresentPtr);
				_origResize = Marshal.GetDelegateForFunctionPointer<ResizeBuffersDelegate>(_origResizePtr);
				if (val4 != null)
				{
					((DisposeBase)val4).Dispose();
				}
				if (val2 != null)
				{
					((DisposeBase)val2).Dispose();
				}
				((DisposeBase)val).Dispose();
				_presentDetourDelegate = PresentHook;
				_resizeDetourDelegate = ResizeBuffersHook;
				PatchVTableEntry(_swapChainVTable, 8, Marshal.GetFunctionPointerForDelegate(_presentDetourDelegate));
				PatchVTableEntry(_swapChainVTable, 13, Marshal.GetFunctionPointerForDelegate(_resizeDetourDelegate));
				MelonLogger.Msg("[ImGui] DX11 SwapChain vtable hooked successfully.");
			}
			finally
			{
				DestroyWindow(intPtr);
			}
		}
		catch (Exception value3)
		{
			MelonLogger.Error($"[ImGui] Install failed: {value3}");
		}
	}

	public static void Uninstall()
	{
		try
		{
			if (_swapChainVTable != IntPtr.Zero)
			{
				if (_origPresentPtr != IntPtr.Zero)
				{
					PatchVTableEntry(_swapChainVTable, 8, _origPresentPtr);
				}
				if (_origResizePtr != IntPtr.Zero)
				{
					PatchVTableEntry(_swapChainVTable, 13, _origResizePtr);
				}
			}
			if (_hwnd != IntPtr.Zero && _origWndProc != IntPtr.Zero)
			{
				SetWindowLongPtrW(_hwnd, -4, _origWndProc);
				_origWndProc = IntPtr.Zero;
			}
		}
		catch (Exception value)
		{
			MelonLogger.Error($"[ImGui] Uninstall error: {value}");
		}
	}

	private unsafe static void PatchVTableEntry(IntPtr vtable, int index, IntPtr newFn)
	{
		byte* num = (byte*)(void*)vtable + (nint)index * (nint)sizeof(IntPtr);
		VirtualProtect((IntPtr)num, (UIntPtr)(ulong)IntPtr.Size, 64u, out var lpflOldProtect);
		*(IntPtr*)num = newFn;
		VirtualProtect((IntPtr)num, (UIntPtr)(ulong)IntPtr.Size, lpflOldProtect, out var _);
	}

	private static int PresentHook(IntPtr swapChainPtr, uint syncInterval, uint flags)
	{
		try
		{
			if (!_initialized)
			{
				InitD3D11(swapChainPtr);
			}
			if (_initialized && (CppObject)(object)_device != (CppObject)null && (CppObject)(object)_context != (CppObject)null && (CppObject)(object)_rtv != (CppObject)null)
			{
				RenderImGuiFrame();
			}
		}
		catch (Exception value)
		{
			MelonLogger.Error($"[ImGui] PresentHook error: {value}");
		}
		return _origPresent(swapChainPtr, syncInterval, flags);
	}

	private static int ResizeBuffersHook(IntPtr swapChainPtr, uint bufferCount, uint width, uint height, int newFormat, uint swapChainFlags)
	{
		ID3D11RenderTargetView? rtv = _rtv;
		if (rtv != null)
		{
			((DisposeBase)rtv).Dispose();
		}
		_rtv = null;
		int result = _origResize(swapChainPtr, bufferCount, width, height, newFormat, swapChainFlags);
		if (_initialized && (CppObject)(object)_swapChain != (CppObject)null && (CppObject)(object)_device != (CppObject)null)
		{
			CreateRenderTargetView();
		}
		return result;
	}

	private static void InitD3D11(IntPtr swapChainPtr)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected Obj, but got Unknown
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		_swapChain = new IDXGISwapChain(swapChainPtr);
		((ComObject)_swapChain).AddRef();
		IDXGIDevice device = ((IDXGIDeviceSubObject)_swapChain).GetDevice<IDXGIDevice>();
		try
		{
			_device = ((ComObject)device).QueryInterface<ID3D11Device>();
			_context = _device.ImmediateContext;
			_hwnd = _swapChain.Description.OutputWindow;
			CreateRenderTargetView();
			if (!_imguiCreated)
			{
				ImGui.CreateContext();
				ImGuiIOPtr iO = ImGui.GetIO();
				ref ImGuiConfigFlags configFlags = ref iO.ConfigFlags;
				configFlags = (ImGuiConfigFlags)((uint)configFlags | 1u);
				ModMenuUI.ApplyStyle();
				CreateImGuiDeviceObjects();
				_imguiCreated = true;
			}
			if (_hwnd != IntPtr.Zero && _origWndProc == IntPtr.Zero)
			{
				_wndProcDelegate = WndProcHook;
				_origWndProc = SetWindowLongPtrW(_hwnd, -4, Marshal.GetFunctionPointerForDelegate(_wndProcDelegate));
			}
			_lastTimeTicks = DateTime.UtcNow.Ticks;
			_initialized = true;
			MelonLogger.Msg($"[ImGui] Initialized D3D11 overlay on HWND 0x{_hwnd.ToInt64():X}");
		}
		finally
		{
			((IDisposable)device)?.Dispose();
		}
	}

	private static void CreateRenderTargetView()
	{
		ID3D11Texture2D buffer = _swapChain.GetBuffer<ID3D11Texture2D>(0);
		try
		{
			_rtv = _device.CreateRenderTargetView((ID3D11Resource)(object)buffer, null);
		}
		finally
		{
			((IDisposable)buffer)?.Dispose();
		}
	}

	private static void RenderImGuiFrame()
	{
		if (_clearTextureCachePending)
		{
			_clearTextureCachePending = false;
			ClearTextureCache();
		}
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		ImGuiIOPtr iO = ImGui.GetIO();
		long ticks = DateTime.UtcNow.Ticks;
		float num = (float)(ticks - _lastTimeTicks) / 10000000f;
		_lastTimeTicks = ticks;
		iO.DeltaTime = ((num > 0f && num < 0.5f) ? num : (1f / 60f));
		GetClientRect(_hwnd, out var lpRect);
		iO.DisplaySize = new Vector2(Math.Max(1, lpRect.Right - lpRect.Left), Math.Max(1, lpRect.Bottom - lpRect.Top));
		iO.MouseDrawCursor = ModState.MenuOpen;
		if (ModState.StyleDirty)
		{
			ModMenuUI.ApplyStyle();
			ModState.StyleDirty = false;
		}
		iO.FontGlobalScale = ModState.FontScale;
		ImGui.NewFrame();
		if (ModState.MenuOpen)
		{
			ModMenuUI.Draw();
		}
		ImGui.Render();
		RenderDrawData(ImGui.GetDrawData());
	}

	private unsafe static void RenderDrawData(ImDrawDataPtr drawData)
	{
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Unknown result type (might be due to invalid IL or missing references)
		//IL_0436: Unknown result type (might be due to invalid IL or missing references)
		//IL_043b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0446: Unknown result type (might be due to invalid IL or missing references)
		//IL_044b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0572: Unknown result type (might be due to invalid IL or missing references)
		//IL_0457: Unknown result type (might be due to invalid IL or missing references)
		//IL_045c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0462: Unknown result type (might be due to invalid IL or missing references)
		//IL_0467: Unknown result type (might be due to invalid IL or missing references)
		//IL_0585: Unknown result type (might be due to invalid IL or missing references)
		//IL_0596: Unknown result type (might be due to invalid IL or missing references)
		if (drawData.DisplaySize.X <= 0f || drawData.DisplaySize.Y <= 0f || drawData.CmdListsCount == 0)
		{
			return;
		}
		ID3D11DeviceContext context = _context;
		ID3D11Device device = _device;
		if ((CppObject)(object)_vb == (CppObject)null || _vbSize < drawData.TotalVtxCount)
		{
			ID3D11Buffer? vb = _vb;
			if (vb != null)
			{
				((DisposeBase)vb).Dispose();
			}
			_vbSize = drawData.TotalVtxCount + 5000;
			BufferDescription val = new BufferDescription(_vbSize * Unsafe.SizeOf<ImDrawVert>(), (BindFlags)1, (ResourceUsage)2, (CpuAccessFlags)65536, (ResourceOptionFlags)0, 0);
			_vb = device.CreateBuffer(val, (Vortice.Direct3D11.SubresourceData?)null);
		}
		if ((CppObject)(object)_ib == (CppObject)null || _ibSize < drawData.TotalIdxCount)
		{
			ID3D11Buffer? ib = _ib;
			if (ib != null)
			{
				((DisposeBase)ib).Dispose();
			}
			_ibSize = drawData.TotalIdxCount + 10000;
			BufferDescription val = new BufferDescription(_ibSize * 2, (BindFlags)2, (ResourceUsage)2, (CpuAccessFlags)65536, (ResourceOptionFlags)0, 0);
			_ib = device.CreateBuffer(val, (Vortice.Direct3D11.SubresourceData?)null);
		}
		MappedSubresource val2 = context.Map((ID3D11Resource)(object)_vb, 0, (MapMode)4, (Vortice.Direct3D11.MapFlags)0);
		MappedSubresource val3 = context.Map((ID3D11Resource)(object)_ib, 0, (MapMode)4, (Vortice.Direct3D11.MapFlags)0);
		ImDrawVert* ptr = (ImDrawVert*)(void*)val2.DataPointer;
		ushort* ptr2 = (ushort*)(void*)val3.DataPointer;
		for (int i = 0; i < drawData.CmdListsCount; i++)
		{
			ImDrawListPtr val4 = drawData.CmdLists[i];
			Buffer.MemoryCopy((void*)val4.VtxBuffer.Data, ptr, val4.VtxBuffer.Size * Unsafe.SizeOf<ImDrawVert>(), val4.VtxBuffer.Size * Unsafe.SizeOf<ImDrawVert>());
			Buffer.MemoryCopy((void*)val4.IdxBuffer.Data, ptr2, val4.IdxBuffer.Size * 2, val4.IdxBuffer.Size * 2);
			ptr += val4.VtxBuffer.Size;
			ptr2 += val4.IdxBuffer.Size;
		}
		context.Unmap((ID3D11Resource)(object)_vb, 0);
		context.Unmap((ID3D11Resource)(object)_ib, 0);
		float x = drawData.DisplayPos.X;
		float num = drawData.DisplayPos.X + drawData.DisplaySize.X;
		float y = drawData.DisplayPos.Y;
		float num2 = drawData.DisplayPos.Y + drawData.DisplaySize.Y;
		Matrix4x4 matrix4x = new Matrix4x4(2f / (num - x), 0f, 0f, 0f, 0f, 2f / (y - num2), 0f, 0f, 0f, 0f, 0.5f, 0f, (num + x) / (x - num), (y + num2) / (num2 - y), 0.5f, 1f);
		*(Matrix4x4*)(void*)context.Map((ID3D11Resource)(object)_constantBuffer, 0, (MapMode)4, (Vortice.Direct3D11.MapFlags)0).DataPointer = matrix4x;
		context.Unmap((ID3D11Resource)(object)_constantBuffer, 0);
		context.OMSetRenderTargets(_rtv, (ID3D11DepthStencilView)null);
		context.RSSetViewport(new Viewport(0f, 0f, drawData.DisplaySize.X, drawData.DisplaySize.Y, 0f, 1f));
		int num3 = Unsafe.SizeOf<ImDrawVert>();
		int num4 = 0;
		context.IASetInputLayout(_inputLayout);
		context.IASetVertexBuffers(0, 1, new ID3D11Buffer[1] { _vb }, new int[1] { num3 }, new int[1] { num4 });
		context.IASetIndexBuffer(_ib, (Format)57, 0);
		context.IASetPrimitiveTopology((PrimitiveTopology)4);
		context.VSSetShader(_vs);
		context.VSSetConstantBuffer(0, _constantBuffer);
		context.PSSetShader(_ps);
		context.PSSetSampler(0, _fontSampler);
		context.OMSetBlendState(_blendState, (float*)null, uint.MaxValue);
		context.OMSetDepthStencilState(_depthStencilState, 0);
		context.RSSetState(_rasterizerState);
		int num5 = 0;
		int num6 = 0;
		Vector2 displayPos = drawData.DisplayPos;
		for (int j = 0; j < drawData.CmdListsCount; j++)
		{
			ImDrawListPtr val5 = drawData.CmdLists[j];
			for (int k = 0; k < val5.CmdBuffer.Size; k++)
			{
				ImDrawCmdPtr val6 = val5.CmdBuffer[k];
				if (val6.UserCallback != IntPtr.Zero)
				{
					continue;
				}
				int num7 = (int)(val6.ClipRect.X - displayPos.X);
				int num8 = (int)(val6.ClipRect.Y - displayPos.Y);
				int num9 = (int)(val6.ClipRect.Z - displayPos.X);
				int num10 = (int)(val6.ClipRect.W - displayPos.Y);
				if (num9 <= num7 || num10 <= num8)
				{
					continue;
				}
				context.RSSetScissorRect(num7, num8, num9, num10);
				if (val6.TextureId != IntPtr.Zero)
				{
					if (_textures.TryGetValue(val6.TextureId, out ID3D11ShaderResourceView value) && (CppObject)(object)value != (CppObject)null)
					{
						context.PSSetShaderResource(0, value);
					}
					else
					{
						context.PSSetShaderResource(0, _fontSrv);
					}
				}
				context.DrawIndexed((int)val6.ElemCount, (int)val6.IdxOffset + num5, (int)val6.VtxOffset + num6);
			}
			num5 += val5.IdxBuffer.Size;
			num6 += val5.VtxBuffer.Size;
		}
	}

	public static IntPtr GetOrCreateTexture(IntPtr nativeTexturePtr)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Expected Obj, but got Unknown
		if (nativeTexturePtr == IntPtr.Zero || (CppObject)(object)_device == (CppObject)null)
		{
			return IntPtr.Zero;
		}
		if (_textures.TryGetValue(nativeTexturePtr, out ID3D11ShaderResourceView value) && (CppObject)(object)value != (CppObject)null)
		{
			return nativeTexturePtr;
		}
		try
		{
			ID3D11Texture2D val = new ID3D11Texture2D(nativeTexturePtr);
			((ComObject)val).AddRef();
			ID3D11ShaderResourceView val2 = _device.CreateShaderResourceView((ID3D11Resource)(object)val, null);
			((ComObject)val).Release();
			GC.SuppressFinalize(val);
			if (_textures.TryAdd(nativeTexturePtr, val2))
			{
				return nativeTexturePtr;
			}
			((DisposeBase)val2).Dispose();
			if (_textures.TryGetValue(nativeTexturePtr, out ID3D11ShaderResourceView value2) && (CppObject)(object)value2 != (CppObject)null)
			{
				return nativeTexturePtr;
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[ImGui] Failed to create sprite texture: " + ex.Message);
		}
		return IntPtr.Zero;
	}

	/// <summary>
	/// Request that every cached sprite SRV be released. The actual disposal happens on the
	/// render thread (see RenderImGuiFrame) because these are D3D11 objects owned by the device.
	/// </summary>
	public static void RequestClearTextureCache()
	{
		_clearTextureCachePending = true;
	}

	public static void ClearTextureCache()
	{
		foreach (KeyValuePair<IntPtr, ID3D11ShaderResourceView> texture in _textures)
		{
			if ((CppObject)(object)texture.Value != (CppObject)null && (CppObject)(object)texture.Value != (CppObject)(object)_fontSrv)
			{
				((DisposeBase)texture.Value).Dispose();
			}
		}
		_textures.Clear();
		if ((CppObject)(object)_fontSrv != (CppObject)null)
		{
			_textures[((CppObject)_fontSrv).NativePointer] = _fontSrv;
		}
	}

	private unsafe static void CreateImGuiDeviceObjects()
	{
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		ID3D11Device device = _device;
		ReadOnlyMemory<byte> readOnlyMemory = Compiler.Compile("\ncbuffer vertexBuffer : register(b0)\n{\n    float4x4 ProjectionMatrix;\n};\nstruct VS_INPUT\n{\n    float2 pos : POSITION;\n    float4 col : COLOR0;\n    float2 uv  : TEXCOORD0;\n};\nstruct PS_INPUT\n{\n    float4 pos : SV_POSITION;\n    float4 col : COLOR0;\n    float2 uv  : TEXCOORD0;\n};\nPS_INPUT main(VS_INPUT input)\n{\n    PS_INPUT output;\n    output.pos = mul(ProjectionMatrix, float4(input.pos.xy, 0.f, 1.f));\n    output.col = input.col;\n    output.uv  = input.uv;\n    return output;\n}", "main", "imgui_vs.hlsl", "vs_4_0", (ShaderFlags)0, (EffectFlags)0);
		ReadOnlyMemory<byte> readOnlyMemory2 = Compiler.Compile("\nstruct PS_INPUT\n{\n    float4 pos : SV_POSITION;\n    float4 col : COLOR0;\n    float2 uv  : TEXCOORD0;\n};\nsampler sampler0;\nTexture2D texture0;\nfloat4 main(PS_INPUT input) : SV_Target\n{\n    return input.col * texture0.Sample(sampler0, input.uv);\n}", "main", "imgui_ps.hlsl", "ps_4_0", (ShaderFlags)0, (EffectFlags)0);
		_vs = device.CreateVertexShader(readOnlyMemory.Span, (ID3D11ClassLinkage)null);
		_ps = device.CreatePixelShader(readOnlyMemory2.Span, (ID3D11ClassLinkage)null);
		InputElementDescription[] array = new InputElementDescription[3]
		{
			new InputElementDescription("POSITION", 0, (Format)16, 0, 0),
			new InputElementDescription("TEXCOORD", 0, (Format)16, 8, 0),
			new InputElementDescription("COLOR", 0, (Format)28, 16, 0)
		};
		_inputLayout = device.CreateInputLayout(array, readOnlyMemory.Span);
		BufferDescription val = new BufferDescription(sizeof(Matrix4x4), (BindFlags)4, (ResourceUsage)2, (CpuAccessFlags)65536, (ResourceOptionFlags)0, 0);
		_constantBuffer = device.CreateBuffer(val, (Vortice.Direct3D11.SubresourceData?)null);
		BlendDescription val2 = new BlendDescription((Blend)5, (Blend)6, (Blend)2, (Blend)6);
		_blendState = device.CreateBlendState(val2);
		RasterizerDescription val3 = new RasterizerDescription((CullMode)1, (FillMode)3);
		val3.ScissorEnable = true;
		val3.DepthClipEnable = true;
		RasterizerDescription val4 = val3;
		_rasterizerState = device.CreateRasterizerState(val4);
		DepthStencilDescription val5 = new DepthStencilDescription(false, (DepthWriteMask)0, (ComparisonFunction)8);
		_depthStencilState = device.CreateDepthStencilState(val5);
		ImGuiIOPtr iO = ImGui.GetIO();
		ImFontAtlasPtr fonts = iO.Fonts;
		fonts.AddFontDefault();
		fonts = iO.Fonts;
		IntPtr intPtr = default;
		int num = default;
		int num2 = default;
		int num3 = default;
		fonts.GetTexDataAsRGBA32(out intPtr, out num, out num2, out num3);
		Texture2DDescription val6 = new Texture2DDescription((Format)28, num, num2, 1, 1, (BindFlags)8, (ResourceUsage)0, (CpuAccessFlags)0, 1, 0, (ResourceOptionFlags)0);
		SubresourceData val7 = new SubresourceData(intPtr, num * num3, 0);
		ID3D11Texture2D val8 = device.CreateTexture2D(val6, new SubresourceData[1] { val7 });
		try
		{
			_fontSrv = device.CreateShaderResourceView((ID3D11Resource)(object)val8, null);
			fonts = iO.Fonts;
			fonts.SetTexID(((CppObject)_fontSrv).NativePointer);
			_textures[((CppObject)_fontSrv).NativePointer] = _fontSrv;
			SamplerDescription val9 = new SamplerDescription((Filter)21, (TextureAddressMode)1, (TextureAddressMode)1, (TextureAddressMode)1, 0f, 0, (ComparisonFunction)8, 0f, 0f);
			_fontSampler = device.CreateSamplerState(val9);
		}
		finally
		{
			((IDisposable)val8)?.Dispose();
		}
	}

	private static IntPtr WndProcHook(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
	{
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		if (msg == 256 || msg == 260)
		{
			int num = (int)wParam;
			if ((lParam.ToInt64() & 0x40000000) == 0)
			{
				if (ModState.RebindingKeyTarget != null)
				{
					if (num != 27)
					{
						ModState.SetKeybind(ModState.RebindingKeyTarget, num);
						ModState.StatusMessage = $"Rebound {ModState.RebindingKeyTarget} to {ModState.GetKeyName(num)}.";
					}
					ModState.RebindingKeyTarget = null;
					return IntPtr.Zero;
				}
				if (num == ModState.KeyToggleMenu || num == ModState.KeyToggleMenuAlt)
				{
					ModState.MenuOpen = !ModState.MenuOpen;
					return IntPtr.Zero;
				}
				if (ModState.MenuOpen && _imguiCreated)
				{
					ImGuiIOPtr iO = ImGui.GetIO();
					if (iO.WantTextInput)
					{
						goto IL_033e;
					}
				}
				if (ModState.SpawnAtMouseHotkey && num == ModState.KeySpawnPlant)
				{
					ModState.MainThreadActions.Enqueue(ModState.InParallelUniverse
						? GameCheats.SpawnParallelPlantAtMouse
						: GameCheats.SpawnPatternAtMouse);
				}
				else if (num == ModState.KeySpawnZombie)
				{
					ModState.MainThreadActions.Enqueue(ModState.InParallelUniverse
						? GameCheats.SpawnParallelZombieAtMouse
						: GameCheats.SpawnZombieAtMouse);
				}
				else if (num == ModState.KeyKillAllZombies)
				{
					ModState.MainThreadActions.Enqueue(GameCheats.KillAllZombies);
				}
				else if (num == ModState.KeyNukeAtMouse)
				{
					ModState.MainThreadActions.Enqueue(GameCheats.NukeAtMouse);
				}
				else if (num == ModState.KeyFreezeZombies)
				{
					ModState.FreezeAllZombies = !ModState.FreezeAllZombies;
					ModState.StatusMessage = "Freeze Zombies: " + (ModState.FreezeAllZombies ? "ON" : "OFF");
				}
				else if (num == ModState.KeyInstantWin)
				{
					ModState.MainThreadActions.Enqueue(GameCheats.FinishCurrentGame);
				}
				else if (num == ModState.KeySpeedToggle)
				{
					ModState.GameSpeed = ((Math.Abs(ModState.GameSpeed - 1f) < 0.05f) ? ModState.FastSpeedPreset : 1f);
					ModState.StatusMessage = $"Game Speed: {ModState.GameSpeed:F1}x";
				}
				else if (num == ModState.KeyInsaneFireRate)
				{
					ModState.InsaneFireRate = !ModState.InsaneFireRate;
					ModState.StatusMessage = "Insane Fire Rate: " + (ModState.InsaneFireRate ? "ON" : "OFF");
				}
				else if (num == ModState.KeyAutoKill)
				{
					ModState.AutoKillZombies = !ModState.AutoKillZombies;
					ModState.StatusMessage = "Auto-Kill Zombies: " + (ModState.AutoKillZombies ? "ON" : "OFF");
				}
				else if (num == ModState.KeyNextWave)
				{
					ModState.MainThreadActions.Enqueue(GameCheats.TriggerNextWave);
				}
			}
		}
		goto IL_033e;
		IL_033e:
		if (ModState.MenuOpen && _imguiCreated)
		{
			ImGuiIOPtr iO2 = ImGui.GetIO();
			HandleImGuiInput(iO2, msg, wParam, lParam);
			if (iO2.WantCaptureMouse && IsMouseMessage(msg))
			{
				return IntPtr.Zero;
			}
			if (iO2.WantCaptureKeyboard && IsKeyboardMessage(msg))
			{
				return IntPtr.Zero;
			}
		}
		return CallWindowProcW(_origWndProc, hWnd, msg, wParam, lParam);
	}

	private static void HandleImGuiInput(ImGuiIOPtr io, uint msg, IntPtr wParam, IntPtr lParam)
	{
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		int num;
		switch (msg)
		{
		case 512u:
			io.AddMousePosEvent((float)(short)(lParam.ToInt64() & 0xFFFF), (float)(short)((lParam.ToInt64() >> 16) & 0xFFFF));
			return;
		case 513u:
		case 515u:
			io.AddMouseButtonEvent(0, true);
			return;
		case 514u:
			io.AddMouseButtonEvent(0, false);
			return;
		case 516u:
		case 518u:
			io.AddMouseButtonEvent(1, true);
			return;
		case 517u:
			io.AddMouseButtonEvent(1, false);
			return;
		case 519u:
		case 521u:
			io.AddMouseButtonEvent(2, true);
			return;
		case 520u:
			io.AddMouseButtonEvent(2, false);
			return;
		case 522u:
		{
			short num2 = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
			io.AddMouseWheelEvent(0f, (float)num2 / 120f);
			return;
		}
		case 258u:
			io.AddInputCharacter((uint)wParam.ToInt64());
			return;
		case 257u:
		case 260u:
		case 261u:
			num = ((msg == 260) ? 1 : 0);
			break;
		case 256u:
			num = 1;
			break;
		default:
			return;
		}
		bool flag = (byte)num != 0;
		ImGuiKey val = VirtualKeyToImGuiKey((int)wParam);
		if ((int)val != 0)
		{
			io.AddKeyEvent(val, flag);
		}
		io.AddKeyEvent((ImGuiKey)4096, (GetKeyState(17) & 0x8000) != 0);
		io.AddKeyEvent((ImGuiKey)8192, (GetKeyState(16) & 0x8000) != 0);
		io.AddKeyEvent((ImGuiKey)16384, (GetKeyState(18) & 0x8000) != 0);
	}

	private static bool IsMouseMessage(uint msg)
	{
		if (msg - 512 <= 10)
		{
			return true;
		}
		return false;
	}

	private static bool IsKeyboardMessage(uint msg)
	{
		if (msg - 256 <= 2 || msg - 260 <= 1)
		{
			return true;
		}
		return false;
	}

	private static ImGuiKey VirtualKeyToImGuiKey(int vk)
	{
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		switch (vk)
		{
		case 8:
			return (ImGuiKey)523;
		case 9:
			return (ImGuiKey)512;
		case 13:
			return (ImGuiKey)525;
		case 27:
			return (ImGuiKey)526;
		case 32:
			return (ImGuiKey)524;
		case 33:
			return (ImGuiKey)517;
		case 34:
			return (ImGuiKey)518;
		case 35:
			return (ImGuiKey)520;
		case 36:
			return (ImGuiKey)519;
		case 37:
			return (ImGuiKey)513;
		case 38:
			return (ImGuiKey)515;
		case 39:
			return (ImGuiKey)514;
		case 40:
			return (ImGuiKey)516;
		case 45:
			return (ImGuiKey)521;
		case 46:
			return (ImGuiKey)522;
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
			return (ImGuiKey)(536 + (vk - 48));
		case 65:
		case 66:
		case 67:
		case 68:
		case 69:
		case 70:
		case 71:
		case 72:
		case 73:
		case 74:
		case 75:
		case 76:
		case 77:
		case 78:
		case 79:
		case 80:
		case 81:
		case 82:
		case 83:
		case 84:
		case 85:
		case 86:
		case 87:
		case 88:
		case 89:
		case 90:
			return (ImGuiKey)(546 + (vk - 65));
		case 112:
		case 113:
		case 114:
		case 115:
		case 116:
		case 117:
		case 118:
		case 119:
		case 120:
		case 121:
		case 122:
		case 123:
			return (ImGuiKey)(572 + (vk - 112));
		default:
			return (ImGuiKey)0;
		}
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool VirtualProtect(IntPtr lpAddress, UIntPtr dwSize, uint flNewProtect, out uint lpflOldProtect);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateWindowExW(uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool DestroyWindow(IntPtr hWnd);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr SetWindowLongPtrW(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

	[DllImport("user32.dll")]
	private static extern IntPtr CallWindowProcW(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

	[DllImport("user32.dll")]
	private static extern short GetKeyState(int nVirtKey);
}
