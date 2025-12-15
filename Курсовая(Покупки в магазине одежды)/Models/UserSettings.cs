using System.IO;
using System.Xml.Serialization;
using System;

public static class UserSettings
{
    private static readonly string _settingsFile = "user_settings.xml";

    public static void SaveUserCredentials(string username, string password)
    {
        try
        {
            var credentials = new UserCredentials
            {
                Username = username,
                Password = password, // В реальном приложении пароль нужно шифровать!
                SaveDate = DateTime.Now
            };

            var serializer = new XmlSerializer(typeof(UserCredentials));
            using (var writer = new StreamWriter(_settingsFile))
            {
                serializer.Serialize(writer, credentials);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка сохранения настроек: {ex.Message}");
        }
    }

    public static UserCredentials LoadUserCredentials()
    {
        try
        {
            if (File.Exists(_settingsFile))
            {
                var serializer = new XmlSerializer(typeof(UserCredentials));
                using (var reader = new StreamReader(_settingsFile))
                {
                    return (UserCredentials)serializer.Deserialize(reader);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка загрузки настроек: {ex.Message}");
        }

        return null;
    }

    public static void ClearCredentials()
    {
        try
        {
            if (File.Exists(_settingsFile))
            {
                File.Delete(_settingsFile);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка удаления настроек: {ex.Message}");
        }
    }
}

[Serializable]
public class UserCredentials
{
    public string Username { get; set; }
    public string Password { get; set; }
    public DateTime SaveDate { get; set; }
}