using System.Runtime.InteropServices;

namespace GameBoost.Core.Native;

/// <summary>
/// Acceso mínimo a NVAPI (nvapi64.dll, viene con el driver NVIDIA) para la vibración digital.
/// NVAPI solo exporta nvapi_QueryInterface; el resto de funciones se obtienen por ID.
/// Los IDs son los usados por herramientas como VibranceGUI. PENDIENTE DE PROBAR EN HARDWARE REAL.
/// </summary>
internal static class NvApi
{
    private const uint Id_Initialize = 0x0150E828;
    private const uint Id_EnumNvidiaDisplayHandle = 0x9ABDD40D;
    private const uint Id_GetDVCInfo = 0x4085DE45;
    private const uint Id_SetDVCLevel = 0x172409B4;

    [StructLayout(LayoutKind.Sequential)]
    internal struct NV_DISPLAY_DVC_INFO
    {
        public uint version;
        public int currentLevel;
        public int minLevel;
        public int maxLevel;
    }

    internal static uint DvcInfoVersion => (uint)Marshal.SizeOf<NV_DISPLAY_DVC_INFO>() | (1u << 16);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int InitializeFn();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int EnumDisplayHandleFn(int index, out IntPtr handle);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetDvcInfoFn(IntPtr handle, uint outputId, ref NV_DISPLAY_DVC_INFO info);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int SetDvcLevelFn(IntPtr handle, uint outputId, int level);

    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr QueryInterface(uint id);

    private static EnumDisplayHandleFn? _enum;
    private static GetDvcInfoFn? _getDvc;
    private static SetDvcLevelFn? _setDvc;
    private static bool? _available;

    internal static bool EnsureInitialized()
    {
        if (_available.HasValue) return _available.Value;
        try
        {
            var init = Get<InitializeFn>(Id_Initialize);
            _enum = Get<EnumDisplayHandleFn>(Id_EnumNvidiaDisplayHandle);
            _getDvc = Get<GetDvcInfoFn>(Id_GetDVCInfo);
            _setDvc = Get<SetDvcLevelFn>(Id_SetDVCLevel);
            _available = init is not null && _enum is not null && _getDvc is not null && _setDvc is not null
                         && init() == 0;
        }
        catch (DllNotFoundException)
        {
            _available = false; // No hay driver NVIDIA.
        }
        catch (EntryPointNotFoundException)
        {
            _available = false;
        }
        return _available.Value;
    }

    private static T? Get<T>(uint id) where T : Delegate
    {
        var ptr = QueryInterface(id);
        return ptr == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(ptr);
    }

    internal static List<IntPtr> EnumDisplays()
    {
        var list = new List<IntPtr>();
        if (_enum is null) return list;
        for (int i = 0; i < 16; i++)
        {
            if (_enum(i, out var h) != 0) break;
            list.Add(h);
        }
        return list;
    }

    internal static NV_DISPLAY_DVC_INFO? GetDvc(IntPtr handle)
    {
        if (_getDvc is null) return null;
        var info = new NV_DISPLAY_DVC_INFO { version = DvcInfoVersion };
        return _getDvc(handle, 0, ref info) == 0 ? info : null;
    }

    internal static bool SetDvc(IntPtr handle, int level) =>
        _setDvc is not null && _setDvc(handle, 0, level) == 0;
}
