using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using EfkN = Effekseer.swig.EffekseerNative;

namespace Effekseer
{
	class Program
	{
		[STAThread]
		[HandleProcessCorruptedStateExceptions]
		static int Main(string[] args)
		{
			// HACK code for mac
			// To load libMonoPosix at first
			try
			{
				var dummy = Effekseer.Utils.Zlib.Decompress(new byte[] { 1, 2, 3, 4 });
			}
			catch (Exception e)
			{
				App.ExportError(e);
				return 1;
			}

			bool gui = true;
			string input = string.Empty;
			string output = string.Empty;
			string format = "efk";
			string export = string.Empty;
			float magnification = 0.0f;
			bool materialCache = false;

			for (int i = 0; i < args.Length; i++)
			{
				if (args[i] == "-cui")
				{
					gui = false;
				}
				else if (args[i] == "-in")
				{
					i++;
					if (i < args.Length)
					{
						input = args[i];
					}
				}
				else if (args[i] == "-o")
				{
					i++;
					if (i < args.Length)
					{
						output = args[i];
					}
				}
				else if (args[i] == "-f")
				{
					i++;
					if (i < args.Length)
					{
						format = args[i];
					}
				}
				else if (args[i] == "-e")
				{
					i++;
					if (i < args.Length)
					{
						export = args[i];
					}
				}
				else if (args[i] == "-m")
				{
					i++;
					if (i < args.Length)
					{
						float.TryParse(args[i], out magnification);
					}
				}
				else if (args[i] == "--materialcache")
				{
					materialCache = true;
				}
				else if (args[i] == "--connect")
				{
					// Sokol.NET: connect the Network panel to host:port at once (the GameEditor's live link)
					i++;
					if (i < args.Length)
					{
						var parts = args[i].Split(':');
						GUI.Manager.LinkTarget = parts[0];
						if (parts.Length > 1 && int.TryParse(parts[1], out int linkPort)) GUI.Manager.LinkPort = linkPort;
						else GUI.Manager.LinkPort = 60000;
					}
				}
				else
				{
					input = args[i];
				}
			}

			if (System.Diagnostics.Debugger.IsAttached)
			{
				return Exec(gui, input, output, export, format, magnification, materialCache);
			}
			else
			{
				try
				{
					return Exec(gui, input, output, export, format, magnification, materialCache);
				}
				catch (Exception e)
				{
					App.ExportError(e);
				}
			}

			return 1;
		}

		static int Exec(bool gui, string input, string output, string export, string format, float magnification, bool materialCache)
		{
			var app = new App();
			if (!app.Initialize(gui))
			{
				return 1;
			}

			try
			{
				if (input != string.Empty)
				{
					Core.LoadFrom(input);
				}

				if (output != string.Empty)
				{
					if (output.EndsWith(".efkproj", StringComparison.OrdinalIgnoreCase))
					{
						// Sokol.NET: the XML project itself (what a person or a model reads and edits)
						Core.Root.SetFullPath(System.IO.Path.GetFullPath(output));
						Core.SaveAsXmlDocument(Core.Root).Save(output);
					}
					else
					{
						Core.SaveTo(output);
					}
				}

				if (export != string.Empty)
				{
					if (magnification == 0.0f)
					{
						magnification = Core.Option.Magnification;
					}

					if (format == "gltf")
					{
						var option = new Effekseer.Exporter.glTFExporterOption();
						option.Scale = magnification;
						var exporter = new Effekseer.Exporter.glTFExporter();
						exporter.Export(export, option);
					}
					else if (format == "glb")
					{
						var option = new Effekseer.Exporter.glTFExporterOption();
						option.Scale = magnification;
						option.Format = Exporter.glTFExporterFormat.glb;
						var exporter = new Effekseer.Exporter.glTFExporter();
						exporter.Export(export, option);
					}
					else
					{
						var binaryExporter = new Binary.Exporter();
						var binary = binaryExporter.Export(Core.Root, magnification);
						System.IO.File.WriteAllBytes(export, binary);
					}
				}
			}
			catch (Exception e)
			{
				System.Console.Error.WriteLine(e.Message);
			}

			try
			{
				if (materialCache)
				{
					if (!IO.MaterialCacheGenerator.GenerateMaterialCaches())
					{
						Core.Dispose();
						return 1;
					}
				}
			}
			catch (Exception e)
			{
				System.Console.Error.WriteLine(e.Message);
			}

			if (gui)
			{
				app.Run();
			}

			Core.Dispose();

			return 0;
		}
	}
}