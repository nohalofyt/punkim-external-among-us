using System;
using System.Runtime.InteropServices;

namespace Punkim;

internal static class NativeMethods
{
	public struct MemoryBasicInformation
	{
		public IntPtr BaseAddress;

		public IntPtr AllocationBase;

		public uint AllocationProtect;

		public IntPtr RegionSize;

		public uint State;

		public uint Protect;

		public uint Type;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	public struct ModuleEntry32W
	{
		public uint dwSize;

		public uint th32ModuleID;

		public uint th32ProcessID;

		public uint GlblcntUsage;

		public uint ProccntUsage;

		public IntPtr modBaseAddr;

		public uint modBaseSize;

		public IntPtr hModule;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string szModule;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
		public string szExePath;
	}

	public const uint ProcessQueryInformation = 1024u;

	public const uint ProcessVmRead = 16u;

	public const uint Th32csSnapModule = 8u;

	public const uint Th32csSnapModule32 = 16u;

	public const uint MemCommit = 4096u;

	public const uint PageNoAccess = 1u;

	public const uint PageGuard = 256u;

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool CloseHandle(IntPtr handle);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern IntPtr CreateToolhelp32Snapshot(uint flags, int pid);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool Module32FirstW(IntPtr snapshot, ref ModuleEntry32W entry);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool Module32NextW(IntPtr snapshot, ref ModuleEntry32W entry);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] buffer, IntPtr size, out IntPtr bytesRead);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern UIntPtr VirtualQueryEx(IntPtr process, IntPtr address, out MemoryBasicInformation info, IntPtr size);

	[DllImport("user32.dll")]
	public static extern short GetAsyncKeyState(int virtualKey);

	[DllImport("user32.dll")]
	public static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	public static extern IntPtr FindWindow(string className, string windowName);

	[DllImport("user32.dll")]
	public static extern bool ShowWindow(IntPtr hWnd, int cmdShow);
}
