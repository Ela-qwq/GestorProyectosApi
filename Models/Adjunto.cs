namespace GestorProyectosAPI.Models;

public class Adjunto
{
    public int Id { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    // RutaRelativa se mantiene por requisito del modelo; con almacenamiento en BD guarda una ruta lógica.
    public string RutaRelativa { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public DateTime FechaSubida { get; set; } = DateTime.UtcNow;

    // Contenido binario del archivo almacenado en la base de datos
    public byte[] Contenido { get; set; } = Array.Empty<byte>();

    public int TareaId { get; set; }
    public Tarea Tarea { get; set; } = null!;
}
