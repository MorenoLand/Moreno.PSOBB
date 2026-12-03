using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class AmbientFlockTestHost : RecordingObjectHost, IAmbientFlockObjectHost
	{
		private readonly ReplayedValues _values;

		public AmbientFlockTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			if (machine.Vector.TryGetProperty("call_005CABA4", out System.Text.Json.JsonElement allocation))
				Allocated = allocation[0].GetUInt32();
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public void ConstructEntityBase(uint instance, uint taskList) => Machine.Call(0x007BA278).Ecx(instance).Arg(taskList).Add();

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();

		public void FreeMemory(uint pointer) => Machine.Call(0x0082E960).Arg(pointer).Add();

		public uint AllocateBlock(int size)
		{
			Machine.Call(0x0082E940).Arg(size).Add();
			return Next(0x0082E940);
		}

		public uint NewObject(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public int NextRandom()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)Next(0x008587A5));
		}

		public uint QueryTrigger()
		{
			Machine.Call(0x00671040).Add();
			return Next(0x00671040);
		}

		public uint GetCurrentArea()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public uint FindEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return Next(0x007B4D18);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x007BA468)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
			return Next(function);
		}

		public void ConstructArchive(uint archive, uint kind, uint descriptor, uint argument2, uint argument3, uint argument4) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument2).Arg(argument3).Arg(argument4).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next(0x005B8638);
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();

		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();

		public void BeginPosedDraw() => Machine.Call(0x0082FA9C).Add();

		public void EndPosedDraw() => Machine.Call(0x0082FAAC).Add();

		public void SetRenderMode(uint mode) => Machine.Call(0x007A94A0).Arg(mode).Add();

		public void RestoreRenderMode() => Machine.Call(0x007A94B0).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void TranslateMatrix(uint matrix, uint vector) => Machine.Call(0x008316B4).Ecx(matrix).Edx(vector).Add();

		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
	}

	[Fact]
	public void AmbientFlockObject_TuningGlobals_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065A500_flock_tuning_globals.json", 10, m =>
		{
			switch (m.Entry)
			{
				case 0x0065A500: AmbientFlockObject.InitializeFirstTuning(m); break;
				case 0x0065A538: AmbientFlockObject.InitializeSecondTuning(m); break;
				case 0x0065B218: AmbientFlockObject.InitializeThirdTuning(m); break;
				case 0x0065A520: AmbientFlockObject.ClearFlag(m); break;
				case 0x0065A52C: AmbientFlockObject.SetFlag(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AmbientFlockObject_Destroy_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065A558_ambient_flock_destroy.json", 15, m =>
		{
			var host = new AmbientFlockTestHost(m);
			switch (m.Entry)
			{
				case 0x0065A558: AmbientFlockObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065A57C: AmbientFlockObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AmbientFlockObject_Update_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065A5F0_ambient_flock_update.json", 220, m =>
		{
			if (m.Entry != 0x0065A5F0)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			AmbientFlockObject.Update(m.Ecx, m, new AmbientFlockTestHost(m));
		});

	[Fact]
	public void AmbientFlockObject_Draw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065AC28_ambient_flock_draw.json", 75, m =>
		{
			if (m.Entry != 0x0065AC28)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			AmbientFlockObject.Draw(m.Ecx, m, new AmbientFlockTestHost(m));
		});

	[Fact]
	public void AmbientFlockObject_AdvanceState_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065AFB8_ambient_flock_state.json", 26, m =>
		{
			if (m.Entry != 0x0065AFB8)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			Assert.Equal(m.Eax, AmbientFlockObject.AdvanceState(m.Ecx, m, new AmbientFlockTestHost(m)));
		});

	[Fact]
	public void AmbientFlockObject_Create_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065B068_ambient_flock_create.json", 46, m =>
		{
			var host = new AmbientFlockTestHost(m);
			switch (m.Entry)
			{
				case 0x0065B068: Assert.Equal(m.Eax, AmbientFlockObject.Create(m.Arg(0), m, host)); break;
				case 0x0065B0E4: Assert.Equal(m.Eax, AmbientFlockObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065B468: Assert.Equal(m.Eax, AmbientFlockObject.InitializeBoids(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AmbientFlockObject_Archive_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065B1F8_ambient_flock_archive.json", 25, m =>
		{
			var host = new AmbientFlockTestHost(m);
			switch (m.Entry)
			{
				case 0x0065B1F8: AmbientFlockObject.ReleaseArchive(m, host); break;
				case 0x0065B238: AmbientFlockObject.LoadArchive(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
