using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace SDataProtectorGUI
{
    public partial class Form1 : Form
    {
        string selectedFile = "";

        const int ROW_SIZE = 134;
        const string MAGIC = "ISD6";
        const byte VERSION = 0x01;
        const int HEADER_SIZE = 32;
        const string SIGNATURE = "Bker";

        public Form1()
        {
            InitializeComponent();
        }

        private void btnSelect_Click(object sender, EventArgs e)
        {
            using OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "SData files (*.SData)|*.SData";
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                selectedFile = dlg.FileName;
                txtFile.Text = selectedFile;
                Log($"Archivo seleccionado: {selectedFile}");
            }
        }

        private void btnEncrypt_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedFile) || !File.Exists(selectedFile))
            {
                Log("❌ Selecciona un archivo válido primero.");
                return;
            }

            byte[] raw = File.ReadAllBytes(selectedFile);
            int validLength = raw.Length - (raw.Length % ROW_SIZE);
            if (validLength != raw.Length)
            {
                Log($"⚠ Ajustando de {raw.Length} a {validLength} bytes ({validLength / ROW_SIZE} filas)");
                Array.Resize(ref raw, validLength);
            }
            else
            {
                Log($"ℹ Tamaño correcto: {raw.Length} bytes ({raw.Length / ROW_SIZE} filas)");
            }

            // Comprimir y encriptar
            byte[] compressed = Compress(raw);
            byte[] key = GetKey();
            byte[] iv = RandomNumberGenerator.GetBytes(16);
            byte[] encrypted = AES_Encrypt(compressed, key, iv);

            // Carpeta en el escritorio
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string outputFolder = Path.Combine(desktop, "SData encriptado");
            Directory.CreateDirectory(outputFolder);

            string outputEncrypted = Path.Combine(outputFolder, "Item.sec");
            string outputDecrypted = Path.Combine(outputFolder, "Item.SData");

            // Guardar archivo encriptado con firma
            using (var fs = new FileStream(outputEncrypted, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(Encoding.ASCII.GetBytes(MAGIC));
                bw.Write(VERSION);
                bw.Write((byte)0x01);
                bw.Write((ushort)HEADER_SIZE);
                bw.Write(raw.Length);
                bw.Write(compressed.Length);
                bw.Write(iv);
                bw.Write(Encoding.ASCII.GetBytes(SIGNATURE.PadRight(8, ' ')));
                bw.Write(encrypted);
            }

            // Guardar desencriptado automáticamente en la misma carpeta
            File.WriteAllBytes(outputDecrypted, raw);

            Log($"✅ Encriptado -> {outputEncrypted} |  {SIGNATURE}");
            Log($"✅ Desencriptado -> {outputDecrypted}");

            // Abrir la carpeta automáticamente
            System.Diagnostics.Process.Start("explorer.exe", outputFolder);
        }

        private void Log(string msg)
        {
            txtLog.AppendText(msg + Environment.NewLine);
        }

        // ---------------- Métodos Auxiliares ----------------

        static byte[] GetKey()
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(Encoding.UTF8.GetBytes("SHY-EP6-ITEM-SDATA-LOCK-2025"));
        }

        static byte[] Compress(byte[] data)
        {
            using var ms = new MemoryStream();
            using (var gz = new GZipStream(ms, CompressionLevel.Optimal))
                gz.Write(data, 0, data.Length);
            return ms.ToArray();
        }

        static byte[] AES_Encrypt(byte[] data, byte[] key, byte[] iv)
        {
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.IV = iv;
            using var enc = aes.CreateEncryptor();
            return enc.TransformFinalBlock(data, 0, data.Length);
        }
    }
}
