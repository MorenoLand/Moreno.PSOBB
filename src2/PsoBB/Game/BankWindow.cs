using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>The calls the bank window states make outside <see cref="BankWindow"/>.</summary>
public interface IBankWindowHost
{
	/// <summary>The window's virtual function at +0x20.</summary>
	bool Ready(byte[] window);

	/// <summary>0x006DC988: the window's confirmation check.</summary>
	bool Confirmed(byte[] window);

	/// <summary>The window's virtual function at +0x14, called with a value and a flag.</summary>
	void Apply(byte[] window, int value, int flag);

	/// <summary>0x006DC7D4: the window's refresh.</summary>
	void Refresh(byte[] window);

	/// <summary>0x00800518: sends a packet.</summary>
	void Send(byte[] packet);
}

/// <summary>The bank window's state handlers, which keep the window's state word at <see cref="StateOffset"/>.</summary>
public static class BankWindow
{
	/// <summary>The offset of the state word.</summary>
	public const int StateOffset = 0x20;

	/// <summary>0x006CA22C: moves the window to state 2 once no bank contents are awaited (<see cref="BankContents.Awaiting"/>).</summary>
	[Original(0x006CA22C)]
	public static void WaitForContents(byte[] window)
	{
		ArgumentNullException.ThrowIfNull(window);
		if (BankContents.Awaiting == 0)
		{
			SetState(window, 2);
		}
	}

	/// <summary>
	/// 0x006CA258: for a window, sets <see cref="BankContents.WordA95ED0"/> to 0x46 and
	/// <see cref="BankContents.WordA95ECC"/> to 3 and moves the window to state 0x11; <see langword="null"/> does nothing.
	/// </summary>
	[Original(0x006CA258)]
	public static void Open(byte[]? window)
	{
		if (window is null)
		{
			return;
		}
		BankContents.WordA95ED0 = 0x46;
		BankContents.WordA95ECC = 3;
		SetState(window, 0x11);
	}

	/// <summary>0x006C9FB4: moves the window to state 0x14.</summary>
	[Original(0x006C9FB4)]
	public static void EnterState14(byte[] window) => SetState(window, 0x14);

	/// <summary>0x006CA240: refreshes the window, requests the bank contents (<see cref="BankContents.RequestContents"/>) and moves to state 1.</summary>
	[Original(0x006CA240)]
	public static void Request(byte[] window, IBankWindowHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.Refresh(window);
		BankContents.RequestContents(host.Send);
		SetState(window, 1);
	}

	/// <summary>
	/// 0x006CA0F0: once the window is ready and confirmed, applies <see cref="BankContents.WordA95ED0"/> with flag 1 and
	/// moves to the state in <see cref="BankContents.WordA95ECC"/>.
	/// </summary>
	[Original(0x006CA0F0)]
	public static void Update(byte[] window, IBankWindowHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (!host.Ready(window) || !host.Confirmed(window))
		{
			return;
		}
		host.Apply(window, BankContents.WordA95ED0, 1);
		SetState(window, BankContents.WordA95ECC);
	}

	private static void SetState(byte[] window, int state)
	{
		ArgumentNullException.ThrowIfNull(window);
		BinaryPrimitives.WriteInt32LittleEndian(window.AsSpan(StateOffset), state);
	}
}
