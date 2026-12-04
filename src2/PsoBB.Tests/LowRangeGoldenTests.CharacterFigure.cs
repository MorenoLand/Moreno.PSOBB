using System;
using PsoBB.Core;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class CharacterFigureHost(LowRangeVector machine) : RecordingObjectHost(machine), ICharacterFigureHost, IOnlineSceneGlobalsHost
	{
		public uint NewBlock { get; set; }
		public uint PlayerRecord { get; set; }
		public uint NewMemory(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return NewBlock; }
		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
		public void DeleteModel(uint model, int flags) => Machine.Call(0x004066CC).Ecx(model).Arg(flags).Add();
		public void DeleteMotionArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void DestroyFigureBase(uint instance) => Machine.Call(0x007A9F38).Ecx(instance).Add();
		public void ConstructFigureBase(uint instance, uint parent) => Machine.Call(0x007A9E5C).Ecx(instance).Arg(parent).Add();
		public void CreateStage(uint owner, int mode) => Machine.Call(0x00410500).Arg(owner).Arg(mode).Add();
		public void SetStageState(uint stage, int state) => Machine.Call(0x004104CC).Ecx(stage).Arg(state).Add();
		public uint GetPlayerRecord(int which) { Machine.Call(0x006C1BCC).Arg(which).Add(); return PlayerRecord; }
		public void ConstructModel(uint model, uint owner, uint record, int third) =>
			Machine.Call(0x004EBA6C).Ecx(model).Arg(owner).Arg(record).Arg(third).Add();
		public void AnimatePlayer(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();
		public void ApplyMotionPreset(uint instance, int preset) => Machine.Call(0x007AA4C8).Ecx(instance).Arg(preset).Add();
		public void UpdatePose(uint instance) => Machine.Call(0x007AA8C8).Ecx(instance).Add();
		public void LoadMotionArchive(uint archive, int mode, uint names, int third, int fourth, int fifth) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(names).Arg(third).Arg(fourth).Arg(fifth).Add();
		public void PushMatrixCopy() => Machine.Call(0x0082D7B0).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, int angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx((uint)angle).Add();
		public void PushMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void DrawModel(uint model) => Machine.Call(0x006926E8).Arg(model).Add();
		public void BeginBlendPass() => Machine.Call(0x004E71A8).Add();
		public void EndBlendPass() => Machine.Call(0x004E71C8).Add();
		public void SetMaterialColor(ReadOnlySpan<float> color) => Machine.Call(0x0082D710).Arg(LowRangeCall.Stack).Data(color).Add();
		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
	}

	[Fact]
	public void CharacterFigure_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00406714_family.json", 120, m =>
		{
			var host = new CharacterFigureHost(m);
			uint Extra(string name) => m.Vector.GetProperty(name).GetUInt32();
			switch (m.Entry)
			{
				case 0x00406714: CharacterFigure.Destroy(m.Ecx, m, host); break;
				case 0x004067DC: CharacterFigure.SetWord94(m.Ecx, (ushort)m.Arg(0), m); break;
				case 0x004067EC: CharacterFigure.DeleteMotionArchive(m, host); break;
				case 0x0040680C: CharacterFigure.Place(m.Ecx, m); break;
				case 0x00406A58:
					host.NewBlock = Extra("buffer");
					CharacterFigure.Initialize(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00406AB4:
					host.Allocated = Extra("allocated");
					host.NewBlock = Extra("buffer");
					Assert.Equal(m.Eax, CharacterFigure.Create(m.Arg(0), m.IntArg(1), m.IntArg(2), m.IntArg(3), m, host)); break;
				case 0x00406B50:
					host.NewBlock = Extra("buffer");
					Assert.Equal(m.Eax, CharacterFigure.Construct(m.Ecx, m.Arg(0), m.IntArg(1), m.IntArg(2), m.IntArg(3), m, host)); break;
				case 0x00406BD8:
					host.NewBlock = Extra("allocated");
					host.PlayerRecord = Extra("player");
					CharacterFigure.Step(m.Ecx, m, host); break;
				case 0x00406FC8: CharacterFigure.SetThirdMotion(m.Ecx, m); break;
				case 0x00407008: CharacterFigure.SetSecondMotion(m.Ecx, m); break;
				case 0x00407048: CharacterFigure.SetIdleMotion(m.Ecx, m); break;
				case 0x0040733C: CharacterFigure.ApplyIdleMotion(m.Ecx, m, host); break;
				case 0x00407084: CharacterFigure.Draw(m.Ecx, m, host); break;
				case 0x00407098: CharacterFigure.DrawModel(m.Ecx, m, host); break;
				case 0x004071C4: CharacterFigure.SetPose(m.Ecx, m.Arg(0), m, host); break;
				case 0x004071E8: CharacterFigure.DrawTinted(m.Arg(0), m.Arg(1), m, host); break;
				case 0x00407298: CharacterFigure.ResetScales(m); break;
				case 0x004072B8:
					host.NewBlock = Extra("allocated");
					Assert.Equal(m.Eax, CharacterFigure.CreateMotionArchive(m, host)); break;
				case 0x004073A8: OnlineSceneGlobals.Reset(m); break;
				case 0x004073E8: OnlineSceneGlobals.ResetScale(m); break;
				case 0x004073F4: OnlineSceneGlobals.ResetTable(m); break;
				case 0x0040743C: OnlineSceneGlobals.ReleaseProgressTextures(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
