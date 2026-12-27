using System;

namespace AppFoundation.Presentation.SingleMachineValidation;

public sealed class SingleMachineValidationCheck
{
    public SingleMachineValidationCheck(string label, string value)
    {
        Label = label ?? throw new ArgumentNullException(nameof(label));
        Value = value ?? throw new ArgumentNullException(nameof(value));
    }

    public string Label { get; }

    public string Value { get; }
}
