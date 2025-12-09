namespace ConfigSetting.Services
{
    interface IConfigSettingService
    {
        string LoadSettingPath(string configName);
        void SaveSettingPath(string configName, string newPath);
    }
}