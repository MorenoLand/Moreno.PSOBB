using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the start-game screen's mode entries and account save at 0x004045DC..0x0040590C call.</summary>
public interface IStartGameModeHost
{
	/// <summary>Runs a mode-entry handler from the table at <c>0x9A2DA0</c> (thiscall on the screen).</summary>
	void RunModeEntry(uint handler, uint instance);

	/// <summary>0x6DC358: the build mode (cdecl, no arguments).</summary>
	int BuildMode();

	/// <summary>0x404A34: releases the screen's window children (thiscall on the screen).</summary>
	void ReleaseWindowChildren(uint instance);

	/// <summary>0x792FE8: the text pointer of entry <paramref name="index"/> in text list <paramref name="list"/> (cdecl).</summary>
	uint GetText(int list, int index);

	/// <summary>0x857FED: wcscpy (cdecl destination, source).</summary>
	void CopyWideString(uint destination, uint source);

	/// <summary>0x82D3C0: reads a binary setting into <paramref name="value"/> (cdecl name, buffer).</summary>
	void ReadSettingBytes(uint name, Span<byte> value);

	/// <summary>0x82D564: writes a string setting (cdecl name, string).</summary>
	void WriteSettingString(uint name, uint value);

	/// <summary>0x82D628: writes a binary setting (cdecl name, data, length).</summary>
	void WriteSettingBytes(uint name, ReadOnlySpan<byte> value);

	/// <summary>0x763FD0: keys the cipher state with <paramref name="length"/> bytes at <paramref name="key"/> (thiscall on the state).</summary>
	void InitializeCipher(Span<byte> cipher, uint key, int length);

	/// <summary>0x763D08: encrypts <paramref name="data"/> in place (thiscall on the state; data, length).</summary>
	void EncryptBlocks(Span<byte> cipher, Span<byte> data);
}

/// <summary>
/// The start-game screen's mode entries (mode word +0x1C, timer +0x60, entry table <c>0x9A2DA0</c>), its reset and the
/// account save it runs before connecting.
/// </summary>
public static class StartGameModeEntries
{
	/// <summary>The mode-entry table: one (entry, update) pair of handlers per mode.</summary>
	public const uint ModeEntries = 0x009A2DA0;

	/// <summary>The setting name "ACCOUNT_CHECK".</summary>
	public const uint AccountCheckName = 0x008F87F0;

	/// <summary>The setting name "ACCOUNT".</summary>
	public const uint AccountName = 0x008F8800;

	/// <summary>The setting name "PASSWORD".</summary>
	public const uint PasswordName = 0x008F8808;

	/// <summary>The empty string the build-mode-1 path stores as the password.</summary>
	public const uint EmptyString = 0x008F8814;

	/// <summary>The account name (0x30 bytes), also the password cipher key.</summary>
	public const uint Account = 0x00A46B9C;

	/// <summary>The password (0x30 bytes).</summary>
	public const uint Password = 0x00A46BCC;

	/// <summary>The bytes of the password and of the cipher key.</summary>
	public const int AccountLength = 0x30;

	/// <summary>The size of the cipher state the save keeps on its stack.</summary>
	public const int CipherStateLength = 0x1100;

	/// <summary>The global the message entries clear.</summary>
	public const uint MessageFlag = 0x00A3A920;

	/// <summary>The five layout floats <see cref="StoreLayoutFloats"/> sets.</summary>
	public const uint LayoutFloats = 0x00A3A924;

	/// <summary>The global the reset clears.</summary>
	public const uint ResetFlag = 0x00A3A93C;

	/// <summary>The message text list.</summary>
	public const int MessageTextList = 0x47;

	/// <summary>
	/// Saves ACCOUNT and the PASSWORD encrypted with the account as key when ACCOUNT_CHECK reads 1; then, in build mode
	/// 1, stores an empty PASSWORD.
	/// </summary>
	[Original(0x004045DC)]
	public static void SaveAccount(INativeMemory memory, IStartGameModeHost host)
	{
		Span<byte> check = stackalloc byte[4];
		check.Clear();
		host.ReadSettingBytes(AccountCheckName, check);
		if (BinaryPrimitives.ReadUInt32LittleEndian(check) == 1)
		{
			host.WriteSettingString(AccountName, Account);
			Span<byte> password = stackalloc byte[AccountLength];
			for (int index = 0; index < AccountLength; index++)
				password[index] = memory.ReadByte(Password + (uint)index);
			Span<byte> cipher = new byte[CipherStateLength];
			host.InitializeCipher(cipher, Account, AccountLength);
			host.EncryptBlocks(cipher, password);
			host.WriteSettingBytes(PasswordName, password);
		}
		if (host.BuildMode() == 1)
			host.WriteSettingString(PasswordName, EmptyString);
	}

	/// <summary>Stores 51, 214, 537, 319.5 and 119 at <c>0xA3A924..0xA3A934</c>.</summary>
	[Original(0x00404AA8)]
	public static void StoreLayoutFloats(INativeMemory memory)
	{
		memory.WriteUInt32(LayoutFloats, 0x424C0000);
		memory.WriteUInt32(LayoutFloats + 4, 0x43560000);
		memory.WriteUInt32(LayoutFloats + 8, 0x44064000);
		memory.WriteUInt32(LayoutFloats + 12, 0x439FC000);
		memory.WriteUInt32(LayoutFloats + 16, 0x42EE0000);
	}

	/// <summary>The mode-5 entry: clears the slot index (+0x58) and enters mode 6.</summary>
	[Original(0x00405734)]
	public static void EnterMode5(uint instance, INativeMemory memory, IStartGameModeHost host)
	{
		memory.WriteUInt32(instance + 0x58, 0);
		EnterMode(instance, 6, memory, host);
	}

	/// <summary>The mode-3 and mode-23 entry: releases the window children.</summary>
	[Original(0x00405760)]
	public static void EnterReleaseMode(uint instance, IStartGameModeHost host) => host.ReleaseWindowChildren(instance);

	/// <summary>Clears the screen's fields, sets +0x30 to 2 and the mode to -1, then enters mode 28 in build mode 1 or mode 26.</summary>
	[Original(0x004057F4)]
	public static void Reset(uint instance, INativeMemory memory, IStartGameModeHost host)
	{
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(instance + 0x30, 2);
		memory.WriteUInt32(ResetFlag, 0);
		memory.WriteUInt32(instance + 0x68, 0);
		memory.WriteUInt32(instance + 0x1C, 0xFFFFFFFF);
		foreach (uint offset in (ReadOnlySpan<uint>)[0x6C, 0x70, 0x74, 0x78, 0x1284, 0x1288, 0x128C, 0x20, 0x24, 0x28, 0x2C, 0x5C, 0x7C, 0x80])
			memory.WriteUInt32(instance + offset, 0);
		EnterMode(instance, host.BuildMode() == 1 ? 28u : 26u, memory, host);
	}

	/// <summary>Shows message 13 of list 0x47 through mode 27 (thiscall, two unused arguments).</summary>
	[Original(0x0040589C)]
	public static void ShowMessage13(uint instance, INativeMemory memory, IStartGameModeHost host) => ShowMessage(instance, 13, memory, host);

	/// <summary>Shows message 12 of list 0x47 through mode 27 (thiscall, two unused arguments).</summary>
	[Original(0x0040590C)]
	public static void ShowMessage12(uint instance, INativeMemory memory, IStartGameModeHost host) => ShowMessage(instance, 12, memory, host);

	private static void ShowMessage(uint instance, int index, INativeMemory memory, IStartGameModeHost host)
	{
		memory.WriteUInt32(MessageFlag, 0);
		NativeObjects.ReleaseChild(instance, 0x1288, memory);
		host.CopyWideString(instance + 0x84, host.GetText(MessageTextList, index));
		EnterMode(instance, 27, memory, host);
	}

	private static void EnterMode(uint instance, uint mode, INativeMemory memory, IStartGameModeHost host)
	{
		if (memory.ReadUInt32(instance + 0x1C) == mode)
			return;
		memory.WriteUInt32(instance + 0x1C, mode);
		memory.WriteUInt32(instance + 0x60, 0);
		uint entry = memory.ReadUInt32(ModeEntries + 8 * mode);
		if (entry != 0)
			host.RunModeEntry(entry, instance);
	}
}
