using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed partial class ProgrammerViewModel : ObservableObject
{
    private readonly Func<string, string> localize;
    private long currentValue;
    private long? pendingValue;
    private BitwiseOp? pendingOp;
    private bool isError;

    public ProgrammerViewModel(Func<string, string>? localize = null)
    {
        this.localize = localize ?? (key => key);
        RefreshDisplays();
    }

    [ObservableProperty]
    private string hexDisplay = "0";

    [ObservableProperty]
    private string decDisplay = "0";

    [ObservableProperty]
    private string octDisplay = "0";

    [ObservableProperty]
    private string binDisplay = "0";

    [ObservableProperty]
    private NumberBase activeBase = NumberBase.Decimal;

    [RelayCommand]
    private void SetActiveBase(string baseName)
    {
        ActiveBase = baseName switch
        {
            "BIN" => NumberBase.Binary,
            "OCT" => NumberBase.Octal,
            "HEX" => NumberBase.Hexadecimal,
            _ => NumberBase.Decimal
        };
    }

    [RelayCommand]
    private void PressKey(string token)
    {
        if (isError)
        {
            currentValue = 0;
            pendingValue = null;
            pendingOp = null;
            isError = false;
        }

        if (token is "AC")
        {
            currentValue = 0;
            pendingValue = null;
            pendingOp = null;
            RefreshDisplays();
            return;
        }

        if (token is "⌫")
        {
            try
            {
                currentValue = ShiftDigitsOut(currentValue, ActiveBase);
            }
            catch
            {
                currentValue = 0;
            }
            RefreshDisplays();
            return;
        }

        if (token is "AND" or "OR" or "XOR")
        {
            CommitPending();
            pendingValue = currentValue;
            pendingOp = token switch
            {
                "AND" => BitwiseOp.And,
                "OR" => BitwiseOp.Or,
                _ => BitwiseOp.Xor
            };
            currentValue = 0;
            RefreshDisplays();
            return;
        }

        if (token is "NOT")
        {
            currentValue = BitwiseOperations.Not(currentValue);
            RefreshDisplays();
            return;
        }

        if (token is "<<")
        {
            currentValue = BitwiseOperations.ShiftLeft(currentValue, 1);
            RefreshDisplays();
            return;
        }

        if (token is ">>")
        {
            currentValue = BitwiseOperations.ShiftRight(currentValue, 1);
            RefreshDisplays();
            return;
        }

        if (token is "=")
        {
            CommitPending();
            RefreshDisplays();
            return;
        }

        if (TryAppendDigit(token))
        {
            RefreshDisplays();
        }
    }

    private bool TryAppendDigit(string token)
    {
        if (token.Length != 1)
        {
            return false;
        }

        var digit = token[0];
        var radix = (int)ActiveBase;
        int value;

        if (digit >= '0' && digit <= '9')
        {
            value = digit - '0';
        }
        else if (digit >= 'A' && digit <= 'F')
        {
            value = digit - 'A' + 10;
        }
        else if (digit >= 'a' && digit <= 'f')
        {
            value = digit - 'a' + 10;
        }
        else
        {
            return false;
        }

        if (value >= radix)
        {
            return false;
        }

        try
        {
            currentValue = checked(currentValue * radix + value);
            return true;
        }
        catch (OverflowException)
        {
            isError = true;
            HexDisplay = DecDisplay = OctDisplay = BinDisplay = localize("Programmer_Error");
            return false;
        }
    }

    private void CommitPending()
    {
        if (pendingOp is null || pendingValue is null)
        {
            return;
        }

        currentValue = pendingOp.Value switch
        {
            BitwiseOp.And => BitwiseOperations.And(pendingValue.Value, currentValue),
            BitwiseOp.Or => BitwiseOperations.Or(pendingValue.Value, currentValue),
            BitwiseOp.Xor => BitwiseOperations.Xor(pendingValue.Value, currentValue),
            _ => currentValue
        };

        pendingOp = null;
        pendingValue = null;
    }

    private static long ShiftDigitsOut(long value, NumberBase numberBase)
    {
        var text = BaseConverter.Format(value, numberBase);
        if (text.Length <= 1)
        {
            return 0;
        }

        var trimmed = text[..^1];
        return BaseConverter.Parse(trimmed, numberBase);
    }

    private void RefreshDisplays()
    {
        if (isError)
        {
            return;
        }

        HexDisplay = BaseConverter.Format(currentValue, NumberBase.Hexadecimal);
        DecDisplay = BaseConverter.Format(currentValue, NumberBase.Decimal);
        OctDisplay = BaseConverter.Format(currentValue, NumberBase.Octal);
        BinDisplay = BaseConverter.Format(currentValue, NumberBase.Binary);
    }

    private enum BitwiseOp { And, Or, Xor }
}
