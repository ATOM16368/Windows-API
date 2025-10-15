using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

class FileMappingDemo
{
    // Импорт необходимых функций Windows API
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr CreateFileMapping(
        SafeFileHandle hFile,
        IntPtr lpFileMappingAttributes,
        uint flProtect,
        uint dwMaximumSizeHigh,
        uint dwMaximumSizeLow,
        string lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr MapViewOfFile(
        IntPtr hFileMappingObject,
        uint dwDesiredAccess,
        uint dwFileOffsetHigh,
        uint dwFileOffsetLow,
        uint dwNumberOfBytesToMap);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool UnmapViewOfFile(IntPtr lpBaseAddress);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool CloseHandle(IntPtr hObject);

    [DllImport("kernel32.dll")]
    static extern void CopyMemory(IntPtr dest, IntPtr src, uint count);

    // Константы для CreateFile
    const uint GENERIC_READ = 0x80000000;
    const uint GENERIC_WRITE = 0x40000000;
    const uint OPEN_EXISTING = 3;

    // Константы для CreateFileMapping
    const uint PAGE_READWRITE = 0x04;

    // Константы для MapViewOfFile
    const uint FILE_MAP_ALL_ACCESS = 0xF001F;

    static void Main()
    {
        // 1. Создание текстового файла
        string filePath = "test.txt";
        File.WriteAllText(filePath, "Привет мир!");

        // 2. Создание объекта File
        SafeFileHandle fileHandle = CreateFile(
            filePath,
            GENERIC_READ | GENERIC_WRITE,
            0,
            IntPtr.Zero,
            OPEN_EXISTING,
            0,
            IntPtr.Zero);

        if (fileHandle.IsInvalid)
        {
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }

        Console.WriteLine($"Дескриптор файла: {fileHandle.DangerousGetHandle()}");

        // 3. Создание объекта File-mapping и отображение файла в память
        IntPtr fileMapping = CreateFileMapping(
            fileHandle,
            IntPtr.Zero,
            PAGE_READWRITE,
            0,
            0,
            null);

        if (fileMapping == IntPtr.Zero)
        {
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }

        IntPtr mapView = MapViewOfFile(
            fileMapping,
            FILE_MAP_ALL_ACCESS,
            0,
            0,
            0);

        if (mapView == IntPtr.Zero)
        {
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
        Console.WriteLine("Базовый адрес отображения файла в памяти: " + mapView);

        // 4. Чтение и изменение содержимого файла
        byte[] data = new byte[1024];
        Marshal.Copy(mapView, data, 0, data.Length);
        string fileContent = Encoding.UTF8.GetString(data).TrimEnd('\0');
        Console.WriteLine($"Содержимое файла до изменения: {fileContent}");

        // Изменение содержимого файла
        string newContent = "Hello, World!";
        byte[] newData = Encoding.UTF8.GetBytes(newContent);
        Marshal.Copy(newData, 0, mapView, newData.Length);

        // Очистка ресурсов
        UnmapViewOfFile(mapView);
        CloseHandle(fileMapping);
        fileHandle.Close();

        // Проверка изменений
        string changedContent = File.ReadAllText(filePath);
        Console.WriteLine($"Содержимое файла после изменения: {changedContent}");
    }    
}