using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace Punkim;

internal static class ConfigStore
{
	public static string FolderPath
	{
		get
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PunkimExternal");
			try
			{
				Directory.CreateDirectory(path);
			}
			catch
			{
			}
			return path;
		}
	}

	public static string FilePath => Path.Combine(FolderPath, "config.json");

	public static AppConfig Load()
	{
		try
		{
			if (!File.Exists(FilePath))
			{
				return new AppConfig();
			}
			using FileStream stream = File.OpenRead(FilePath);
			DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
			AppConfig config = serializer.ReadObject(stream) as AppConfig;
			return config ?? new AppConfig();
		}
		catch
		{
			return new AppConfig();
		}
	}

	public static bool Save(AppConfig config)
	{
		try
		{
			DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppConfig));
			using MemoryStream memory = new MemoryStream();
			serializer.WriteObject(memory, config);
			byte[] data = memory.ToArray();
			string temp = FilePath + ".tmp";
			File.WriteAllBytes(temp, data);
			if (File.Exists(FilePath))
			{
				File.Delete(FilePath);
			}
			File.Move(temp, FilePath);
			return true;
		}
		catch
		{
			return false;
		}
	}
}
