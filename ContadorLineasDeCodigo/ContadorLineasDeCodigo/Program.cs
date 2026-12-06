using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Programa2A_ContadorLOC
{
    // Estructura para almacenar las métricas de cada clase encontrada
    public class MetricaClase
    {
        public string Nombre { get; set; }
        public int LineasCodigo { get; set; }
        public int CantidadMetodos { get; set; }

        public MetricaClase(string nombre)
        {
            Nombre = nombre;
            LineasCodigo = 0;
            CantidadMetodos = 0;
        }
    }

    // Estructura para almacenar el resumen completo de un archivo .cs
    public class ResultadoArchivo
    {
        public string NombreArchivo { get; set; }
        public int TotalLineasFisicas { get; set; }
        public int LineasEnBlanco { get; set; }
        public int LineasComentarios { get; set; }
        public int LineasCodigo { get; set; }
        public int LineasSoloLlaves { get; set; }
        public LinkedList<MetricaClase> Clases { get; set; }

        public ResultadoArchivo(string nombreArchivo)
        {
            NombreArchivo = nombreArchivo;
            Clases = new LinkedList<MetricaClase>();
        }
    }

    // Módulo principal de conteo de LOC
    public static class ContadorLOC
    {
        public static ResultadoArchivo AnalizarArchivo(string ruta)
        {
            if (!File.Exists(ruta))
                throw new FileNotFoundException("No se encontró el archivo especificado.", ruta);

            // Almacenamos las líneas en LinkedList<string> (biblioteca estándar)
            var lineasArchivo = new LinkedList<string>(File.ReadAllLines(ruta));
            var resultado = new ResultadoArchivo(Path.GetFileName(ruta));

            bool enComentarioBloque = false;
            MetricaClase claseActual = null;
            int nivelLlaves = 0;
            int nivelInicioClase = -1;

            foreach (string lineaOriginal in lineasArchivo)
            {
                resultado.TotalLineasFisicas++;

                if (string.IsNullOrWhiteSpace(lineaOriginal) && !enComentarioBloque)
                {
                    resultado.LineasEnBlanco++;
                    continue;
                }

                string codigoLimpio = ExtraerCodigoSinComentarios(lineaOriginal, ref enComentarioBloque);

                if (string.IsNullOrWhiteSpace(codigoLimpio))
                {
                    if (string.IsNullOrWhiteSpace(lineaOriginal))
                        resultado.LineasEnBlanco++;
                    else
                        resultado.LineasComentarios++;
                    continue;
                }

                // Es una línea efectiva de código (LOC)
                resultado.LineasCodigo++;
                string trimmed = codigoLimpio.Trim();

                if (trimmed == "{" || trimmed == "}" || trimmed == "};")
                    resultado.LineasSoloLlaves++;

                // Detectar declaración de clase
                string nombreClase = DetectarNombreClase(trimmed);
                if (nombreClase != null)
                {
                    claseActual = new MetricaClase(nombreClase);
                    resultado.Clases.AddLast(claseActual);
                    nivelInicioClase = nivelLlaves;
                }

                // Contar apertura y cierre de llaves
                int llavesAbiertas = ContarCaracter(trimmed, '{');
                int llavesCerradas = ContarCaracter(trimmed, '}');

                if (claseActual != null)
                {
                    claseActual.LineasCodigo++;

                    // Detectar métodos dentro de la clase (nivel de llave inmediatamente superior al de la clase)
                    if (nivelLlaves == nivelInicioClase + 1 && EsFirmaMetodo(trimmed))
                    {
                        claseActual.CantidadMetodos++;
                    }
                }

                nivelLlaves += llavesAbiertas - llavesCerradas;

                // Cerrar seguimiento de la clase actual cuando se cierra su llave principal
                if (claseActual != null && llavesCerradas > 0 && nivelLlaves <= nivelInicioClase)
                {
                    claseActual = null;
                    nivelInicioClase = -1;
                }
            }

            return resultado;
        }

        private static string ExtraerCodigoSinComentarios(string linea, ref bool enComentarioBloque)
        {
            var sb = new StringBuilder();
            bool enCadena = false;

            for (int i = 0; i < linea.Length; i++)
            {
                char actual = linea[i];
                char siguiente = (i + 1 < linea.Length) ? linea[i + 1] : '\0';

                if (enComentarioBloque)
                {
                    if (actual == '*' && siguiente == '/')
                    {
                        enComentarioBloque = false;
                        i++;
                    }
                    continue;
                }

                // Control de cadenas de texto para no confundir "//" o "/*" dentro de un string
                if (actual == '"' && (i == 0 || linea[i - 1] != '\\'))
                {
                    enCadena = !enCadena;
                    sb.Append(actual);
                    continue;
                }

                if (!enCadena)
                {
                    if (actual == '/' && siguiente == '/')
                        break; // Ignorar el resto de la línea (comentario // o ///)

                    if (actual == '/' && siguiente == '*')
                    {
                        enComentarioBloque = true;
                        i++;
                        continue;
                    }
                }

                sb.Append(actual);
            }

            return sb.ToString();
        }

        private static string DetectarNombreClase(string linea)
        {
            // Evitar falsos positivos dentro de cadenas
            if (linea.Contains("\"")) return null;

            string[] tokens = linea.Split(new[] { ' ', '\t', ':', '<', '(' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length - 1; i++)
            {
                if (tokens[i] == "class")
                    return tokens[i + 1];
            }
            return null;
        }

        private static bool EsFirmaMetodo(string linea)
        {
            if (linea.Contains(";") || linea.Contains("=") || linea.Contains("\""))
                return false;

            if (!linea.Contains("(") || !linea.Contains(")"))
                return false;

            string[] palabrasReservadas = { "if", "for", "foreach", "while", "switch", "catch", "using", "lock" };
            string inicio = linea.TrimStart();
            foreach (string kw in palabrasReservadas)
            {
                if (inicio.StartsWith(kw + " ") || inicio.StartsWith(kw + "("))
                    return false;
            }
            return true;
        }

        private static int ContarCaracter(string texto, char objetivo)
        {
            int conteo = 0;
            bool enCadena = false;
            for (int i = 0; i < texto.Length; i++)
            {
                if (texto[i] == '"' && (i == 0 || texto[i - 1] != '\\'))
                    enCadena = !enCadena;
                else if (!enCadena && texto[i] == objetivo)
                    conteo++;
            }
            return conteo;
        }
    }

    // Programa principal
    class Program
    {
        static void Main()
        {
            Console.WriteLine("=== PROGRAMA 2A (PSP0.1): CONTADOR DE LÍNEAS DE CÓDIGO (LOC) ===");
            Console.WriteLine("1) Analizar un archivo .cs específico");
            Console.WriteLine("2) Analizar todos los archivos .cs de una carpeta");
            Console.WriteLine("3) Autoprueba: Contar este mismo archivo (Program.cs)");
            Console.Write("Elige una opción: ");

            string opcion = Console.ReadLine();

            try
            {
                switch (opcion)
                {
                    case "1":
                        Console.Write("Ingrese la ruta del archivo .cs: ");
                        string ruta = (Console.ReadLine() ?? "").Trim('"');
                        MostrarResultado(ContadorLOC.AnalizarArchivo(ruta));
                        break;

                    case "2":
                        Console.Write("Ingrese la ruta de la carpeta del proyecto: ");
                        string carpeta = (Console.ReadLine() ?? "").Trim('"');
                        AnalizarCarpeta(carpeta);
                        break;

                    case "3":
                        // Busca Program.cs subiendo dos niveles desde bin\Debug
                        string rutaPropia = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\Program.cs"));
                        if (!File.Exists(rutaPropia))
                        {
                            Console.Write("No se halló automáticamente. Ingrese ruta de Program.cs: ");
                            rutaPropia = (Console.ReadLine() ?? "").Trim('"');
                        }
                        MostrarResultado(ContadorLOC.AnalizarArchivo(rutaPropia));
                        break;

                    default:
                        Console.WriteLine("Opción no válida.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }

            Console.WriteLine("\nPresione cualquier tecla para salir...");
            Console.ReadKey();
        }

        static void AnalizarCarpeta(string carpeta)
        {
            if (!Directory.Exists(carpeta))
            {
                Console.WriteLine("La carpeta no existe.");
                return;
            }

            string[] archivos = Directory.GetFiles(carpeta, "*.cs", SearchOption.AllDirectories);
            int totalGlobalLOC = 0;

            foreach (string archivo in archivos)
            {
                // Ignorar archivos autogenerados de obj/ y bin/
                if (archivo.Contains(@"\obj\") || archivo.Contains(@"\bin\"))
                    continue;

                var res = ContadorLOC.AnalizarArchivo(archivo);
                totalGlobalLOC += res.LineasCodigo;
                MostrarResultado(res);
            }

            Console.WriteLine($"\n==========================================");
            Console.WriteLine($"TOTAL LOC DEL PROYECTO: {totalGlobalLOC}");
            Console.WriteLine($"==========================================");
        }

        static void MostrarResultado(ResultadoArchivo r)
        {
            Console.WriteLine($"\n--- Archivo: {r.NombreArchivo} ---");
            Console.WriteLine($"Líneas físicas totales:        {r.TotalLineasFisicas}");
            Console.WriteLine($"Líneas en blanco:             {r.LineasEnBlanco}");
            Console.WriteLine($"Líneas de comentarios:        {r.LineasComentarios}");
            Console.WriteLine($"LOC Efectivas (Estándar PSP): {r.LineasCodigo}");
            Console.WriteLine($"LOC sin llaves aisladas:      {r.LineasCodigo - r.LineasSoloLlaves}");

            if (r.Clases.Count > 0)
            {
                Console.WriteLine("\nDesglose por Clase (PSP0.1):");
                foreach (var c in r.Clases)
                {
                    Console.WriteLine($"  - Clase: {c.Nombre,-20} | Métodos: {c.CantidadMetodos,2} | LOC: {c.LineasCodigo}");
                }
            }
        }
    }
}
