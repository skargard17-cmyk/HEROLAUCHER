using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;
using System.Xml;

namespace HeroLauncher;

internal static class TravaXpDoFlash
{
	public static bool? ValorDoPedido(string pedido)
	{
		try
		{
			XmlDocument xmlDocument = new XmlDocument();
			xmlDocument.XmlResolver = null;
			XmlDocument xmlDocument2 = xmlDocument;
			xmlDocument2.LoadXml(pedido);
			XmlNode xmlNode = xmlDocument2.SelectSingleNode("/invoke/arguments")?.FirstChild;
			if (xmlNode == null || xmlNode.NextSibling != null || (xmlNode.Name != "true" && xmlNode.Name != "false"))
			{
				return null;
			}
			return xmlNode.Name == "true";
		}
		catch (XmlException)
		{
			return null;
		}
	}

	public static bool? ConsultarOuGravar(string servidor, string token, bool gravar, string pedido)
	{
		if (!gravar)
		{
			return Pedir(servidor, token, null);
		}
		bool? gravar2 = ValorDoPedido(pedido);
		if (!gravar2.HasValue)
		{
			return null;
		}
		return Pedir(servidor, token, gravar2);
	}

	public static bool? Pedir(string servidor, string token, bool? gravar)
	{
		if (string.IsNullOrEmpty(token))
		{
			return null;
		}
		try
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			string text = servidor + "/api/trava-xp";
			byte[] array = null;
			if (gravar.HasValue)
			{
				array = Encoding.UTF8.GetBytes(javaScriptSerializer.Serialize(new
				{
					k = token,
					ligada = gravar.Value
				}));
			}
			else
			{
				text = text + "?k=" + Uri.EscapeDataString(token);
			}
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(text);
			httpWebRequest.Timeout = 4000;
			httpWebRequest.ReadWriteTimeout = 4000;
			httpWebRequest.AllowAutoRedirect = false;
			httpWebRequest.Proxy = null;
			httpWebRequest.ConnectionGroupName = "HeroLegend-TravaXP";
			if (gravar.HasValue)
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
			if (dictionary != null && dictionary.TryGetValue("ok", out var value) && true.Equals(value) && dictionary.TryGetValue("ligada", out var value2) && value2 is bool)
			{
				return (bool)value2;
			}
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
		catch (XmlException)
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
