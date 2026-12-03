using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace HeroLauncher;

internal static class BotDoFlash
{
	public static bool? Pedir(string servidor, string token, bool? ligar, int prazo)
	{
		if (string.IsNullOrEmpty(token))
		{
			return null;
		}
		try
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			string text = servidor + "/api/bot-labirinto";
			byte[] array = null;
			if (ligar.HasValue)
			{
				array = Encoding.UTF8.GetBytes(javaScriptSerializer.Serialize(new
				{
					k = token,
					ligado = ligar.Value
				}));
			}
			else
			{
				object obj = text;
				text = string.Concat(obj, "?k=", Uri.EscapeDataString(token), "&t=", DateTime.UtcNow.Ticks);
			}
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(text);
			httpWebRequest.Timeout = prazo;
			httpWebRequest.ReadWriteTimeout = prazo;
			httpWebRequest.AllowAutoRedirect = false;
			httpWebRequest.Proxy = null;
			httpWebRequest.ConnectionGroupName = "HeroLegend-ModoBot";
			if (ligar.HasValue)
			{
				httpWebRequest.Method = "POST";
				httpWebRequest.ContentType = "application/json";
				httpWebRequest.ContentLength = array.Length;
				using Stream stream = httpWebRequest.GetRequestStream();
				stream.Write(array, 0, array.Length);
			}
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
			if (httpWebResponse.StatusCode != HttpStatusCode.OK)
			{
				return null;
			}
			Dictionary<string, object> dictionary = javaScriptSerializer.Deserialize<Dictionary<string, object>>(streamReader.ReadToEnd());
			if (dictionary == null || !dictionary.TryGetValue("ligado", out var value) || !(value is bool))
			{
				return null;
			}
			if (!ligar.HasValue && (!dictionary.TryGetValue("ok", out var value2) || !true.Equals(value2)))
			{
				return null;
			}
			return (bool)value;
		}
		catch (WebException ex)
		{
			if (ex.Response != null)
			{
				ex.Response.Close();
			}
		}
		catch (IOException)
		{
		}
		catch (ArgumentException)
		{
		}
		catch (InvalidOperationException)
		{
		}
		return null;
	}
}
