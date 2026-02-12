using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;

namespace FileExplorerApp
{
    public partial class Form1 : Form
    {
        // Variable para guardar la ruta actual
        private string rutaActual;

        public Form1()
        {
            InitializeComponent();
            InicializarIconos(); // Generamos los iconos al iniciar
            listViewArchivos.View = View.LargeIcon;
            listViewArchivos.View = View.Tile;

            // Cargar ruta inicial (Mis Documentos)
            CargarDirectorio(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            CargarUnidadesArbol();
        }
        #region Generación Avanzada de Iconos (GDI+)

        private void InicializarIconos()
        {
            // 1. AUMENTAMOS EL TAMAÑO PARA QUE SE VEAN GRANDES
            imageListLarge.ImageSize = new Size(64, 64); // Tamaño grande
            imageListLarge.ColorDepth = ColorDepth.Depth32Bit;

            // imageListSmall se queda igual para el árbol de la izquierda
            imageListSmall.ImageSize = new Size(16, 16);
            imageListSmall.ColorDepth = ColorDepth.Depth32Bit;

            // Lista de estilos (Clave, Color Fondo, Texto)
            var estilos = new List<(string key, Color color, string texto)>
    {
        // 2. AGREGAMOS EL ICONO PARA DESCONOCIDOS CON "?"
        ("unknown", Color.LightSlateGray, "?"),

        ("folder", Color.FromArgb(255, 200, 0), ""), // Carpeta
        
        // Documentos
        ("txt", Color.WhiteSmoke, "TXT"),
        ("pdf", Color.DarkRed, "PDF"),
        ("doc", Color.DodgerBlue, "W"),
        ("xls", Color.ForestGreen, "X"),
        ("ppt", Color.DarkOrange, "P"),
        
        // Código
        ("cs", Color.Purple, "C#"),
        ("py", Color.SteelBlue, "PY"),
        ("html", Color.DarkOrange, "<>"),
        ("json", Color.Black, "{ }"),

        // Multimedia
        ("img", Color.Turquoise, "IMG"),
        ("mp3", Color.HotPink, "♫"),
        ("video", Color.IndianRed, "▶"),
        ("zip", Color.SaddleBrown, "ZIP")
    };

            // Generar iconos
            foreach (var estilo in estilos)
            {
                imageListSmall.Images.Add(estilo.key, GenerarIconoDinamico(16, estilo.color, estilo.texto));
                // Generamos la versión grande de 64x64
                imageListLarge.Images.Add(estilo.key, GenerarIconoDinamico(64, estilo.color, estilo.texto));
            }
        }

        // Dibuja un icono con borde, color de fondo y texto centrado
        private Bitmap GenerarIconoDinamico(int size, Color fondo, string texto)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                // Mejorar calidad del dibujo
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                // 1. Dibujar fondo (forma de archivo con esquina doblada simulada o simple cuadrado)
                Rectangle rect = new Rectangle(0, 0, size - 1, size - 1);
                using (Brush b = new SolidBrush(fondo))
                {
                    g.FillRectangle(b, rect);
                }
                g.DrawRectangle(Pens.DarkGray, rect);

                // 2. Dibujar texto si existe (ej: "C#", "PDF")
                if (!string.IsNullOrEmpty(texto))
                {
                    // Ajustar fuente según tamaño del icono
                    float fontSize = size > 16 ? 8 : 6;
                    using (Font f = new Font("Arial", fontSize, FontStyle.Bold))
                    {
                        // Calcular posición para centrar el texto
                        SizeF textSize = g.MeasureString(texto, f);
                        float x = (size - textSize.Width) / 2;
                        float y = (size - textSize.Height) / 2;

                        // Sombra del texto para legibilidad
                        g.DrawString(texto, f, Brushes.Black, x + 1, y + 1);
                        // Texto blanco
                        g.DrawString(texto, f, Brushes.White, x, y);
                    }
                }
                else if (fondo == Color.FromArgb(255, 200, 0)) // Lógica especial para carpetas
                {
                    // Dibujar una línea arriba para simular la pestaña de la carpeta
                    g.FillRectangle(Brushes.NavajoWhite, 1, 3, size - 2, 2);
                }
            }
            return bmp;
        }

        #endregion

        #region Lógica Principal

        private async void CargarDirectorio(string ruta)
        {
            if (string.IsNullOrEmpty(ruta) || !Directory.Exists(ruta)) return;

            rutaActual = ruta;
            lblStatus.Text = $"Cargando: {ruta}...";
            listViewArchivos.Items.Clear();

            try
            {
                // Usamos Task.Run para no congelar la UI mientras lee el disco
                var items = await Task.Run(() => ObtenerItemsDeDirectorio(ruta));

                listViewArchivos.Items.AddRange(items.ToArray());

                // Actualizar contadores
                int carpetas = items.Count(i => i.SubItems[1].Text == "Carpeta");
                int archivos = items.Count - carpetas;
                lblStatus.Text = $"{carpetas} Carpetas, {archivos} Archivos | Ruta: {ruta}";
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("No tienes permisos para acceder a esta carpeta.", "Acceso Denegado", MessageBoxButtons.OK, MessageBoxIcon.Error);
                NavegarAtras();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private List<ListViewItem> ObtenerItemsDeDirectorio(string ruta)
        {
            var listaItems = new List<ListViewItem>();
            var infoDirectorio = new DirectoryInfo(ruta);

            // 1. Carpetas
            foreach (var dir in infoDirectorio.GetDirectories())
            {
                var item = new ListViewItem(dir.Name);
                item.ImageKey = "folder";
                item.SubItems.Add("Carpeta");
                item.SubItems.Add("");
                item.SubItems.Add(dir.LastWriteTime.ToString());
                item.Tag = dir.FullName;
                listaItems.Add(item);
            }

            // 2. Archivos
            foreach (var file in infoDirectorio.GetFiles())
            {
                var item = new ListViewItem(file.Name);
                item.SubItems.Add(Path.GetExtension(file.Name));
                item.SubItems.Add(FormatearBytes(file.Length));
                item.SubItems.Add(file.LastWriteTime.ToString());
                item.Tag = file.FullName;
                item.ImageKey = ObtenerKeyDeIcono(file.Extension);
                listaItems.Add(item);
            }

            return listaItems;
        }

        private void CargarUnidadesArbol()
        {
            treeViewDirectorios.Nodes.Clear();
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.IsReady)
                {
                    TreeNode nodo = new TreeNode(drive.Name);
                    nodo.Tag = drive.Name;
                    nodo.ImageKey = "folder";
                    nodo.SelectedImageKey = "folder";
                    treeViewDirectorios.Nodes.Add(nodo);
                }
            }
        }
        #endregion

        #region Eventos de la Interfaz

        private void btnAbrir_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    CargarDirectorio(fbd.SelectedPath);
                }
            }
        }

        private void btnAtras_Click(object sender, EventArgs e)
        {
            NavegarAtras();
        }

        private void btnRefrescar_Click(object sender, EventArgs e)
        {
            CargarDirectorio(rutaActual);
        }

        private void treeViewDirectorios_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node.Tag != null)
                CargarDirectorio(e.Node.Tag.ToString());
        }

        private void listViewArchivos_DoubleClick(object sender, EventArgs e)
        {
            if (listViewArchivos.SelectedItems.Count == 0) return;

            var item = listViewArchivos.SelectedItems[0];
            string path = item.Tag.ToString();
            string tipo = item.SubItems[1].Text;

            if (tipo == "Carpeta")
            {
                CargarDirectorio(path);
            }
            else
            {
                AbrirArchivo(path);
            }
        }
        #endregion

        #region Helpers

        private void NavegarAtras()
        {
            if (!string.IsNullOrEmpty(rutaActual))
            {
                var directorioPadre = Directory.GetParent(rutaActual);
                if (directorioPadre != null)
                {
                    CargarDirectorio(directorioPadre.FullName);
                }
            }
        }

        private void AbrirArchivo(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se puede abrir: {ex.Message}");
            }
        }
        private string ObtenerKeyDeIcono(string extension)
        {
            string ext = extension.TrimStart('.').ToLower();

            switch (ext)
            {
                case "txt": return "txt";
                case "pdf": return "pdf";
                case "doc": case "docx": return "doc";
                case "xls": case "xlsx": case "csv": return "xls";
                case "ppt": case "pptx": return "ppt";
                case "cs": return "cs";
                case "py": return "py";
                case "html": case "htm": case "xml": return "html";
                case "json": return "json";
                case "jpg": case "jpeg": case "png": case "bmp": case "gif": return "img";
                case "mp3": case "wav": return "mp3";
                case "mp4": case "avi": case "mkv": return "video";
                case "zip": case "rar": return "zip";

                // 4. SI NO CONOCE EL ARCHIVO, RETORNA "UNKNOWN" (EL "?")
                default: return "unknown";
            }
        }

        private string FormatearBytes(long bytes)
        {
            string[] sufijos = { "B", "KB", "MB", "GB", "TB" };
            int contador = 0;
            double numero = bytes;
            while (numero >= 1024 && contador < sufijos.Length - 1)
            {
                numero /= 1024;
                contador++;
            }
            return $"{numero:0.##} {sufijos[contador]}";
        }
        #endregion
    }
}