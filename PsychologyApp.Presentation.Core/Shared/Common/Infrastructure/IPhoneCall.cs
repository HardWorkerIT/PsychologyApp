namespace PsychologyApp.Presentation.Shared.Common.Infrastructure;

/// <summary>Tries to open the phone app with the number already entered.</summary>
public interface IPhoneCall
{
    Task<bool> TryDialAsync(string number);
}
