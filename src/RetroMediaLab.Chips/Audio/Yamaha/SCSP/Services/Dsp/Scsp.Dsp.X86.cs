using System.ComponentModel;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Compilation.X64;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Register;
using static RetroMediaLab.Chips.Common.Compilation.X64.X64Width;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed class X86Compiler : NativeCompiler
        {
            protected override bool SkipUnusedCalculations => false;
            protected override X64Register PointerRegister => Rdi;
            protected override X64Width PointerWidth => Dword;
            protected override void Begin()
            {
                _a.Push(Rbx);_a.Push(Rdi);_a.Push(Rsi);_a.Push(Rbp);
                _a.Load(Rsp,20,Rbx,Dword); // cdecl context after four four-byte pushes.
                LoadMemory("Shifted",Rsi);LoadMemory("Inputs",Rbp);
            }
            protected override bool StateRegister(string name,out X64Register register)
            {
                if(name=="Shifted"){register=Rsi;return true;}
                if(name=="Inputs"){register=Rbp;return true;}
                register=default;return false;
            }
            protected override void End()
            {
                StoreMemory("Shifted",Rsi);StoreMemory("Inputs",Rbp);Move(0,Rax);
                _a.Pop(Rbp);_a.Pop(Rsi);_a.Pop(Rdi);_a.Pop(Rbx);_a.Return();
            }
            protected override void Multiply()
            {
                _a.Unary(X64Unary.MultiplySigned,Rcx,Dword); // signed EDX:EAX = EAX * ECX
                _a.Append([0x0F,0xAC,0xD0,12]); // shrd eax,edx,12: low 32 bits of signed product >> 12.
            }
        }

        private sealed class X86CodeBuffer : SafeHandle
        {
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate void Entry(nint context);
            private Entry? _entry;
            public override bool IsInvalid => handle == 0;
            private X86CodeBuffer() : base(0,true) { }

            internal static unsafe X86CodeBuffer Create(ReadOnlySpan<byte> code)
            {
                if(!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture!=Architecture.X86)
                    throw new PlatformNotSupportedException("SCSP x86 code requires a Windows x86 process.");
                X86CodeBuffer block=new();bool published=false;
                try
                {
                    block.SetHandle(VirtualAlloc(0,(nuint)code.Length,0x3000,4));
                    if(block.IsInvalid)throw new Win32Exception(Marshal.GetLastWin32Error());
                    code.CopyTo(new Span<byte>((void*)block.handle,code.Length));
                    if(!VirtualProtect(block.handle,(nuint)code.Length,0x20,out _)
                       || !FlushInstructionCache(GetCurrentProcess(),block.handle,(nuint)code.Length))
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                    block._entry=Marshal.GetDelegateForFunctionPointer<Entry>(block.handle);
                    published=true;return block;
                }
                finally {if(!published)block.Dispose();}
            }

            internal void Execute(nint context)
            {
                bool borrowed=false;
                try {DangerousAddRef(ref borrowed);_entry!(context);}
                finally {if(borrowed)DangerousRelease();}
            }
            protected override bool ReleaseHandle() => VirtualFree(handle,0,0x8000);
            [DllImport("kernel32.dll",SetLastError=true)] private static extern nint VirtualAlloc(nint address,nuint size,uint type,uint protection);
            [DllImport("kernel32.dll",SetLastError=true)] private static extern bool VirtualProtect(nint address,nuint size,uint protection,out uint previous);
            [DllImport("kernel32.dll",SetLastError=true)] private static extern bool VirtualFree(nint address,nuint size,uint type);
            [DllImport("kernel32.dll",SetLastError=true)] private static extern bool FlushInstructionCache(nint process,nint address,nuint size);
            [DllImport("kernel32.dll")] private static extern nint GetCurrentProcess();
        }
    }
}
