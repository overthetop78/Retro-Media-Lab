#if DEBUG
using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000.Execution;

internal static partial class Cpu68000LiteralAccess
{
    internal delegate ReadOnlySpan<ushort> Getter();

    internal static readonly Getter? InstructionMap =
        Create(typeof(Cpu68000<ICpu68000Bus>).GetMethod(LiteralConstants.SourceGetterName,
            BindingFlags.Static | BindingFlags.NonPublic));

    private static Getter? Create(MethodInfo? source)
    {
        if (!RuntimeFeature.IsDynamicCodeSupported || source is null || !source.IsStatic
            || source.ReturnType != typeof(ReadOnlySpan<ushort>) || source.GetParameters().Length != 0)
            return null;
        try
        {
            byte[]? body = source.GetMethodBody()?.GetILAsByteArray();
            if (body is null) return null;
            int offset = 0;
            while (offset < body.Length && body[offset] == LiteralConstants.Nop) offset++;
            // Only accept the compiler's pure literal getter: ldtoken, CreateSpan, ret.
            if (body.Length != offset + LiteralConstants.GetterInstructionBytes || body[offset] != LiteralConstants.LoadToken || body[offset + LiteralConstants.CallInstructionOffset] != LiteralConstants.Call || body[^1] != LiteralConstants.Return)
                return null;
            var context = source.DeclaringType?.GetGenericArguments();
            FieldInfo? field = source.Module.ResolveField(BitConverter.ToInt32(body, offset + LiteralConstants.FieldTokenOffset), context, null);
            if (field is null || (field.Attributes & LiteralConstants.RequiredFieldAttributes) != LiteralConstants.RequiredFieldAttributes) return null;
            MethodBase? call = source.Module.ResolveMethod(BitConverter.ToInt32(body, offset + LiteralConstants.CallTokenOffset), context, null);
            if (call is not MethodInfo createSpan || createSpan.DeclaringType != typeof(RuntimeHelpers)
                || createSpan.Name != nameof(RuntimeHelpers.CreateSpan) || createSpan.ReturnType != typeof(ReadOnlySpan<ushort>))
                return null;

            // Anonymous hosting avoids inheriting the calling Debug module's JIT flags.
            var method = new DynamicMethod(LiteralConstants.AccessorPrefix + source.DeclaringType!.Name + LiteralConstants.IdentifierSeparator + source.Name,
                typeof(ReadOnlySpan<ushort>), Type.EmptyTypes, true);
            ILGenerator il = method.GetILGenerator();
            il.Emit(OpCodes.Ldtoken, field); il.Emit(OpCodes.Call, createSpan); il.Emit(OpCodes.Ret);
            var native = method.CreateDelegate<Getter>();
            var original = source.CreateDelegate<Getter>();
            return MemoryMarshal.AsBytes(native()).SequenceEqual(MemoryMarshal.AsBytes(original())) ? native : null;
        }
        catch (Exception error) when (error is NotSupportedException or MemberAccessException
            or ArgumentException or InvalidProgramException)
        {
            return null;
        }
    }
}
#endif
