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

/// <summary>The bank's amount dialog, held at +0x34 of the bank window.</summary>
public sealed class BankAmountDialog
{
	/// <summary>The flag set when the amount is accepted.</summary>
	public const ushort AcceptedFlag = 2;

	/// <summary>The flag set when the dialog is cancelled.</summary>
	public const ushort CancelledFlag = 4;

	/// <summary>Gets or sets the word at +0x60.</summary>
	public ushort Flags { get; set; }

	/// <summary>Gets or sets the amount at +0x70.</summary>
	public int Amount { get; set; }
}

/// <summary>The calls the bank meseta dialogs make beyond those of <see cref="IBankWindowHost"/>.</summary>
public interface IBankMesetaHost : IBankWindowHost
{
	/// <summary>0x007772BC on the window's character (+0x24): takes the deposited meseta from the character.</summary>
	void TakeFromCharacter(int amount);

	/// <summary>0x00770D30 on the window's character (+0x24): gives the withdrawn meseta to the character.</summary>
	void GiveToCharacter(int amount);

	/// <summary>Gets a value indicating whether the window has a meseta display at +0x40.</summary>
	bool HasMesetaDisplay { get; }

	/// <summary>0x0073F040 on the meseta display: shows the bank's meseta.</summary>
	void ShowBankMeseta(int meseta);

	/// <summary>0x007127B0: releases the dialog.</summary>
	void Release(BankAmountDialog dialog);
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

	/// <summary>The state an accepted meseta dialog moves the window to.</summary>
	public const int MesetaDoneState = 3;

	/// <summary>
	/// 0x006C9B94: the deposit dialog. Once accepted, deposits its amount (<see cref="BankContents.DepositMeseta"/>), takes it
	/// from the character, saves the bank to the system record and shows the bank's meseta, then applies 0x46 with flag 1,
	/// moves to state 3 and releases the dialog. Once cancelled, applies, moves to state 4 and releases it.
	/// </summary>
	[Original(0x006C9B94)]
	public static void ConfirmDeposit(byte[] window, ref BankAmountDialog? dialog, IBankMesetaHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		ConfirmAmount(window, ref dialog, host, amount =>
		{
			BankContents.DepositMeseta(amount, host.Send);
			host.TakeFromCharacter(amount);
		}, 4);
	}

	/// <summary>
	/// 0x006C9E14: the withdrawal dialog, as <see cref="ConfirmDeposit"/> but with <see cref="BankContents.WithdrawMeseta"/>
	/// (whose result it ignores), giving the amount to the character, and state 0xB on cancel.
	/// </summary>
	[Original(0x006C9E14)]
	public static void ConfirmWithdrawal(byte[] window, ref BankAmountDialog? dialog, IBankMesetaHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		ConfirmAmount(window, ref dialog, host, amount =>
		{
			BankContents.WithdrawMeseta(amount, host.Send);
			host.GiveToCharacter(amount);
		}, 0xB);
	}

	private static void ConfirmAmount(byte[] window, ref BankAmountDialog? dialog, IBankMesetaHost host, Action<int> transfer, int cancelState)
	{
		if (dialog is null)
		{
			return;
		}
		int state;
		if ((dialog.Flags & BankAmountDialog.AcceptedFlag) != 0)
		{
			transfer(dialog.Amount);
			BankContents.SaveToRecord();
			if (host.HasMesetaDisplay)
			{
				host.ShowBankMeseta(BinaryPrimitives.ReadInt32LittleEndian((BankContents.Contents ?? throw new InvalidOperationException("The bank contents are not allocated.")).AsSpan(4)));
			}
			state = MesetaDoneState;
		}
		else if ((dialog.Flags & BankAmountDialog.CancelledFlag) != 0)
		{
			state = cancelState;
		}
		else
		{
			return;
		}
		host.Apply(window, 0x46, 1);
		SetState(window, state);
		host.Release(dialog);
		dialog = null;
	}

	private static void SetState(byte[] window, int state)
	{
		ArgumentNullException.ThrowIfNull(window);
		BinaryPrimitives.WriteInt32LittleEndian(window.AsSpan(StateOffset), state);
	}
}
