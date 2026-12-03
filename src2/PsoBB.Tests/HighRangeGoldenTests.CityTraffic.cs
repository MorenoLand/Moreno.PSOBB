using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class CityTrafficTestHost(LowRangeVector machine) : RecordingObjectHost(machine), ICityTrafficHost
	{
		private readonly Dictionary<uint, int> _used = [];
		private int _poses;

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Ret(0x005CABA4);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Ret(function);
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Ret(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint kind, uint descriptor) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(0u).Arg(0u).Arg(0u).Add();

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint LoadTextureList(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Ret(0x008009DC);
		}

		public void UnbindTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
		public void FreeTextureList(uint list) => Machine.Call(0x0082E960).Arg(list).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public uint IsTaskLive(uint instance)
		{
			Machine.Call(0x008173B4).Ecx(instance).Add();
			return Ret(0x008173B4);
		}

		public int Random()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)Ret(0x008587A5));
		}

		public void ConstructVehicleBase(uint instance, uint manager) => Machine.Call(0x007BA278).Ecx(instance).Arg(manager).Add();
		public void InitializeVehicle(uint instance) => Machine.Call(0x00644F58).Ecx(instance).Add();
		public void DeleteLaneModel(uint instance, int flags) => Machine.Call(0x0044BBAC).Ecx(instance).Arg(flags).Add();

		public uint GetLaneArchive(uint lanes)
		{
			Machine.Call(0x006494A0).Arg(lanes).Add();
			return Ret(0x006494A0);
		}

		public uint GetLaneTextures(uint lanes)
		{
			Machine.Call(0x006494AC).Arg(lanes).Add();
			return Ret(0x006494AC);
		}

		public void ConstructLaneModel(uint instance, uint model, uint flag) => Machine.Call(0x0052D584).Ecx(instance).Arg(model).Arg(flag).Add();
		public void ShiftModelTexture(uint model, int first, int second) => Machine.Call(0x0052DDAC).Ecx(model).Arg(first).Arg(second).Add();
		public void SetMotionFrame(uint motion, uint frame) => Machine.Call(0x008304C8).Ecx(motion).Arg(frame).Add();

		public void GetPosedPoint(uint model, out CityTrafficPoint point)
		{
			Machine.Call(0x0082FACC).Ecx(model).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Add();
			uint[] poses = Machine.Vector.GetProperty("poses").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			point = new CityTrafficPoint { X = poses[_poses * 3], Y = poses[_poses * 3 + 1], Z = poses[_poses * 3 + 2] };
			_poses++;
		}

		public void SubtractPoint(ref CityTrafficPoint left, in CityTrafficPoint right) =>
			Machine.Call(0x0082F9C4).Data<uint>([left.X, left.Y, left.Z]).Data<uint>([right.X, right.Y, right.Z]).Add();

		public float PointLength(in CityTrafficPoint point)
		{
			Machine.Call(0x00782868).Arg(LowRangeCall.Stack).Data<uint>([point.X, point.Y, point.Z]).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x00782868));
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void DrawModelPlain(uint model) => Machine.Call(0x0082E1E8).Arg(model).Add();
		public void DrawChunkModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void PlaySound(uint sound, uint position, uint first, uint second) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Add();
		public void ConstructEntityBase(uint instance, uint argument) => Machine.Call(0x007B4B48).Ecx(instance).Arg(argument).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void InitializeColliders(uint instance, ReadOnlySpan<uint> record, int count) =>
			Machine.Call(0x007B9A88).Ecx(instance).Arg(LowRangeCall.Stack).Arg(count).Data(record).Add();

		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void ReleaseHandle(uint address) => Machine.Call(0x007A7C2C).Arg(address).Add();
		public void DestroyHandleHolderBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructSecondVariant(uint instance, uint parent, uint spawn) => Machine.Call(0x006462D4).Ecx(instance).Arg(parent).Arg(spawn).Add();
	}

	[Fact]
	public void CityTrafficDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00645364_city_traffic_draw.json", 24, m => CityTrafficVehicle.Draw(m.Ecx, m, new CityTrafficTestHost(m)));

	[Fact]
	public void CityTrafficManager_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00645478_city_traffic_manager.json", 9, m =>
		{
			CityTrafficTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00645478: CityTrafficManager.DeleteLaneModels(m, host); break;
				case 0x006454A8: Assert.Equal(m.Eax, CityTrafficManager.Construct(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void CityTrafficUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006454FC_city_traffic_update.json", 61, m => CityTrafficManager.Update(m.Ecx, m, new CityTrafficTestHost(m)));

	[Fact]
	public void CityTrafficResources_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00645884_city_traffic_resources.json", 24, m =>
		{
			CityTrafficTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00645AE8: Assert.Equal(m.Eax, CityTrafficResources.GetModel(m.Arg(0), m)); break;
				case 0x00645B00: Assert.Equal(m.Eax, CityTrafficResources.GetMotion(m.Arg(0), m)); break;
				case 0x00645B18: CityTrafficResources.Load(m, host); break;
				case 0x00645AA4: CityTrafficResources.Release(m, host); break;
				case 0x00645884: CityTrafficResources.Initialize(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void CityDoorDestroy_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00645BB4_city_door_destroy.json", 43, m =>
		{
			CityTrafficTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00645C4C: CityDoorObject.Destroy(m.Ecx, m, host); break;
				case 0x00645BFC: CityDoorObject.DestroyScaled(m.Ecx, m, host); break;
				case 0x00645CD8: CityDoorObject.DestroySecond(m.Ecx, m, host); break;
				case 0x00645D4C: CityDoorObject.DestroyThird(m.Ecx, m, host); break;
				case 0x00645DC0: CityDoorObject.DestroyFourth(m.Ecx, m, host); break;
				case 0x00645E34: CityDoorObject.DestroyHandleHolder(m.Ecx, m, host); break;
				case 0x00645BB4: CityDoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00645BD8: CityDoorObject.DeletingDestroyScaled(m.Ecx, m.Arg(0), m, host); break;
				case 0x00645CB4: CityDoorObject.DeletingDestroySecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x00645D28: CityDoorObject.DeletingDestroyThird(m.Ecx, m.Arg(0), m, host); break;
				case 0x00645D9C: CityDoorObject.DeletingDestroyFourth(m.Ecx, m.Arg(0), m, host); break;
				case 0x00645E10: CityDoorObject.DeletingDestroyHandleHolder(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void CityDoorStates_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00645EB0_city_door_states.json", 45, m =>
		{
			CityTrafficTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00645EB0: CityDoorObject.UpdateClosed(m.Ecx, m, host); break;
				case 0x00645EEC: CityDoorObject.UpdateClosing(m.Ecx, m, host); break;
				case 0x00645F5C: CityDoorObject.UpdateOpen(m.Ecx, m, host); break;
				case 0x00645F88: CityDoorObject.PlayClosingSound(m.Ecx, host); break;
				case 0x00645FA0: CityDoorObject.PlayOpeningSound(m.Ecx, host); break;
				case 0x00645FB8: Assert.Equal(m.Eax, CityDoorObject.Step(m.Ecx, m, host)); break;
				case 0x00645FEC: Assert.Equal(m.Eax, CityDoorObject.IsInView(m.Ecx, m, host)); break;
				case 0x006461F8: CityDoorObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void CityDoorConstruct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064607C_city_door_construct.json", 13, m =>
		{
			CityTrafficTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x006460D8: Assert.Equal(m.Eax, CityDoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x0064607C: Assert.Equal(m.Eax, CityDoorObject.ConstructScaled(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00646000: Assert.Equal(m.Eax, CityDoorObject.CreateScaled(m.Arg(0), m, host)); break;
				case 0x00646258: Assert.Equal(m.Eax, CityDoorObject.CreateSecondVariant(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
