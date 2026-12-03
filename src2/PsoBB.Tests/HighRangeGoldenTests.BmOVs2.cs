using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class BmOVs2Host : RecordingObjectHost, IBmOVs2Host
	{
		private readonly ReplayedValues _values;

		public BmOVs2Host(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = new ReplayedValues(machine).Next("r005CABA4");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("r007BA468");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void RemoveFromEntityTable(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("r005B8610");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("r005B8624");
		}

		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void ConstructVariant5(uint instance, uint spawn) => Machine.Call(0x0063FCBC).Ecx(instance).Arg(spawn).Add();

		public uint CreateSpawnHandle(uint spawn)
		{
			Machine.Call(0x0065F960).Arg(spawn).Add();
			return _values.Next("r0065F960");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void DestroyParent(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void DestroyMember(uint member) => Machine.Call(0x005770EC).Ecx(member).Add();
		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();
		public void SendRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
	}

	[Fact]
	public void BmOVs2Signs_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063F01C_bm_o_vs2_signs.json", 101, m =>
		{
			var host = new BmOVs2Host(m);
			switch (m.Entry)
			{
				case 0x0063F01C: BmOVs2SignObjects.DeletingDestroyBase(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F0B4: BmOVs2SignObjects.DestroyBase(m.Ecx, m, host); break;
				case 0x0063F040: BmOVs2SignObjects.DeletingDestroyVariant1(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F064: BmOVs2SignObjects.DestroyVariant1(m.Ecx, m, host); break;
				case 0x0063F140: BmOVs2SignObjects.DeletingDestroyVariant2(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F164: BmOVs2SignObjects.DestroyVariant2(m.Ecx, m, host); break;
				case 0x0063F1B4: BmOVs2SignObjects.DeletingDestroyVariant3(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F1D8: BmOVs2SignObjects.DestroyVariant3(m.Ecx, m, host); break;
				case 0x0063F228: BmOVs2SignObjects.DeletingDestroyVariant4(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F24C: BmOVs2SignObjects.DestroyVariant4(m.Ecx, m, host); break;
				case 0x0063F29C: BmOVs2SignObjects.DeletingDestroyVariant5(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F2C0: BmOVs2SignObjects.DestroyVariant5(m.Ecx, m, host); break;
				case 0x0063F310: BmOVs2SignObjects.DeletingDestroyVariant6(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F334: BmOVs2SignObjects.DestroyVariant6(m.Ecx, m, host); break;
				case 0x0063F660: BmOVs2SignObjects.Draw(m.Ecx, m, host); break;
				case 0x0063F6B4: BmOVs2SignObjects.Release(m, host); break;
				case 0x0063F6D4: Assert.Equal(m.Eax, BmOVs2SignObjects.CreateVariant1(m.Arg(0), m, host)); break;
				case 0x0063F74C: Assert.Equal(m.Eax, BmOVs2SignObjects.ConstructVariant1(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063F830: Assert.Equal(m.Eax, BmOVs2SignObjects.CreateVariant2(m.Arg(0), m, host)); break;
				case 0x0063F8A8: Assert.Equal(m.Eax, BmOVs2SignObjects.ConstructVariant2(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063F98C: Assert.Equal(m.Eax, BmOVs2SignObjects.CreateVariant3(m.Arg(0), m, host)); break;
				case 0x0063FA04: Assert.Equal(m.Eax, BmOVs2SignObjects.ConstructVariant3(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063FAE8: Assert.Equal(m.Eax, BmOVs2SignObjects.CreateVariant4(m.Arg(0), m, host)); break;
				case 0x0063FB60: Assert.Equal(m.Eax, BmOVs2SignObjects.ConstructVariant4(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063FC44: Assert.Equal(m.Eax, BmOVs2SignObjects.CreateVariant5(m.Arg(0), host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BmOVs2Counter_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063F384_bm_o_vs2_counter.json", 80, m =>
		{
			var host = new BmOVs2Host(m);
			switch (m.Entry)
			{
				case 0x0063F384: BmOVs2CounterObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063F3A8: BmOVs2CounterObject.Destroy(m.Ecx, m, host); break;
				case 0x0063F424: Assert.Equal(m.Eax, BmOVs2CounterObject.AlwaysAccepts()); break;
				case 0x0063F440: AssertBmOVs2Float(m, BmOVs2CounterObject.ApplyHit(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063F42C: AssertBmOVs2Float(m, BmOVs2CounterObject.ApplyHitResultA(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063F638: AssertBmOVs2Float(m, BmOVs2CounterObject.ApplyHitResultB(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063F64C: AssertBmOVs2Float(m, BmOVs2CounterObject.ApplyHitResultC(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private static void AssertBmOVs2Float(LowRangeVector machine, float actual) =>
		Assert.Equal(machine.Vector.GetProperty("st0").GetUInt32(), BitConverter.SingleToUInt32Bits(actual));
}
