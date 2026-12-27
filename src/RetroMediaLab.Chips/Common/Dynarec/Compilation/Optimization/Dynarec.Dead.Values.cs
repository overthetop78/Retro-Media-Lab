using System;
using System.Collections.Generic;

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
            var keepInstructions = new bool[region.Blocks.Length][];
            var keepPhis = new bool[region.Blocks.Length][];
            for (int b = 0; b < region.Blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                keepInstructions[b] = new bool[block.Instructions.Length];
                keepPhis[b] = new bool[block.Phis.Length];
                Array.Fill(keepInstructions[b], true);
                Array.Fill(keepPhis[b], true);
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
            while (work.TryDequeue(out int value))
            {
                Definition definition = definitions[value];
                if (definition.Phi)
                {
                    if (!keepPhis[definition.Block][definition.Position]) continue;
                    keepPhis[definition.Block][definition.Position] = false;
                    foreach (PhiInput input in region.Blocks[definition.Block].Phis[definition.Position].Inputs)
                        Drop(input.Value);
                }
                else
                {
                    if (!keepInstructions[definition.Block][definition.Position]) continue;
                    keepInstructions[definition.Block][definition.Position] = false;
                    IrInstruction instruction = region.Blocks[definition.Block].Instructions[definition.Position];
                    Drop(instruction.A); Drop(instruction.B); Drop(instruction.C);
                }
            }
            var blocks = new IrBlock[region.Blocks.Length];
            for (int b = 0; b < blocks.Length; b++)
            {
                IrBlock block = region.Blocks[b];
                var phis = new List<Phi>();
                var instructions = new List<IrInstruction>();
                for (int i = 0; i < block.Phis.Length; i++)
                    if (keepPhis[b][i]) phis.Add(block.Phis[i]);
                for (int i = 0; i < block.Instructions.Length; i++)
                    if (keepInstructions[b][i]) instructions.Add(block.Instructions[i]);
                blocks[b] = new(block.Id, phis.ToArray(), instructions.ToArray(), block.Terminal);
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
