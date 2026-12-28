using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal static partial class RegionOptimizer
    {
        private readonly record struct Definition(bool Valid, int Block, int Position,
            bool Phi, bool Removable);

        private static IrRegion RemoveDeadValues(IrRegion region)
        {
            int count = region.Types.Length;
            var uses = new int[count];
            var definitions = new Definition[count];
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                for (int i = 0; i < block.Phis.Length; i++)
                {
                    Phi phi = block.Phis[i];
                    definitions[phi.Result.Id] = new(true, b, i, true, true);
                    foreach (PhiInput input in phi.Inputs) Use(input.Value);
                }
                for (int i = 0; i < block.Instructions.Length; i++)
                {
                    IrInstruction instruction = block.Instructions[i];
                    if (!instruction.Result.IsNone)
                        definitions[instruction.Result.Id] = new(true, b, i, false, Pure(instruction.Op));
                    Use(instruction.A); Use(instruction.B); Use(instruction.C);
                    if (instruction.Op is IrOp.Guard or IrOp.BudgetGuard) Exit(instruction.Auxiliary);
                    if (instruction.Op is IrOp.LoadMemory or IrOp.StoreMemory)
                    {
                        Exit((int)instruction.Immediate);
                        Exit((int)instruction.High);
                    }
                    if (instruction.Op == IrOp.Service)
                    {
                        ServiceCallSite call = region.Calls[instruction.Auxiliary];
                        foreach (Value argument in call.Arguments) Use(argument);
                        Exit(call.FaultExitMap);
                        Exit(call.SuccessExitMap);
                    }
                }
                if (block.Terminal.Kind == TerminalKind.Branch) Use(block.Terminal.Condition);
                if (block.Terminal.Kind == TerminalKind.Exit) Exit(block.Terminal.ExitMap);
            }
            var work = new Queue<int>();
            for (int i = 0; i < count; i++)
                if (definitions[i].Valid && definitions[i].Removable && uses[i] == 0) work.Enqueue(i);
            if (work.Count == 0) return region;
            var touched = new bool[region.Blocks.Length];
            while (work.TryDequeue(out int value))
            {
                Definition definition = definitions[value];
                touched[definition.Block] = true;
                if (definition.Phi)
                {
                    foreach (PhiInput input in region.Blocks[definition.Block].Phis[definition.Position].Inputs)
                        Drop(input.Value);
                }
                else
                {
                    IrInstruction instruction = region.Blocks[definition.Block].Instructions[definition.Position];
                    Drop(instruction.A); Drop(instruction.B); Drop(instruction.C);
                }
            }
            var blocks = region.Blocks.ToArray();
            var phis = new List<Phi>();
            var instructions = new List<IrInstruction>();
            for (int b = 0; b < blocks.Length; b++)
            {
                if (!touched[b]) continue;
                IrBlock block = blocks[b];
                phis.Clear();
                instructions.Clear();
                foreach (Phi phi in block.Phis)
                    if (uses[phi.Result.Id] != 0) phis.Add(phi);
                foreach (IrInstruction instruction in block.Instructions)
                    if (instruction.Result.IsNone || uses[instruction.Result.Id] != 0 ||
                        !definitions[instruction.Result.Id].Removable)
                        instructions.Add(instruction);
                blocks[b] = new(block.Id, CollectionsMarshal.AsSpan(phis),
                    CollectionsMarshal.AsSpan(instructions), block.Terminal);
            }
            return Rebuild(region, blocks);

            void Use(Value value)
            {
                if (!value.IsNone) uses[value.Id] = checked(uses[value.Id] + 1);
            }
            void Exit(int index)
            {
                foreach (StateBinding binding in region.Exits[index].Bindings) Use(binding.Value);
                foreach (LocationBinding binding in region.Exits[index].LocationValues) Use(binding.Value);
            }
            void Drop(Value value)
            {
                if (value.IsNone) return;
                int id = value.Id;
                if (--uses[id] == 0 && definitions[id].Valid && definitions[id].Removable)
                    work.Enqueue(id);
            }
        }
    }
}
