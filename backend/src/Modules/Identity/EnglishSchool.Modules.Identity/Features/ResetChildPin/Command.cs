namespace EnglishSchool.Modules.Identity.Features.ResetChildPin;

/// <summary>A guardian sets a new PIN for their child.</summary>
/// <param name="Pin">Exactly 6 digits, not all the same and not a straight run.</param>
public sealed record ResetChildPinCommand(string Pin);
