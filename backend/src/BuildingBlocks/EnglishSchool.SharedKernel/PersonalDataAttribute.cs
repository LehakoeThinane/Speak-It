namespace EnglishSchool.SharedKernel;

/// <summary>
/// Marks a property that holds personal data, so data export and deletion jobs can find it by reflection.
/// </summary>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class PersonalDataAttribute : Attribute;
