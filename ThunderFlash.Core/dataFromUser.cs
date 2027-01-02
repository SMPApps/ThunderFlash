using System;
using System.Threading;
using System.Threading.Tasks;

namespace ThunderFlash.Core;


public enum UserDataType
{
	Text,
	Password,
	Warning
}


public class UserDataManager
{
	private static readonly Lazy<UserDataManager> _instance = 
        new Lazy<UserDataManager>(() => new UserDataManager());

    public static UserDataManager Instance => _instance.Value;
	
	public Func<string?, string?>? GetText { get; set; }
	public Func<string?, string?>? GetPassword { get; set; }
	public Func<string?, bool>? GetWarning { get; set; }
	
	public string? GetData(UserDataType type, string guiText)
	{
		switch (type)
		{
			case UserDataType.Text:
				if (GetText!=null)
				{
					return GetText(guiText);
				}
				break;
			
			case UserDataType.Password:
				if (GetPassword!=null)
				{
					return GetPassword(guiText);
				}
				break;
			
			case UserDataType.Warning:
				if (GetWarning!=null)
				{
					return GetWarning(guiText).ToString();
				}
				break;
		}
		return null;
	}
	
}


public class CancelException : Exception
{
	public CancelException()
	{
	}
	
	public CancelException(string msg)
		: base(msg)
	{
	}
	
	public CancelException(string msg, Exception innerException)
		: base(msg, innerException)
	{
	}
}