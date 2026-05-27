using System.ComponentModel.DataAnnotations;

namespace VideoToPdfPipeline.Configuration;

/// <summary>
/// Configuration settings for Ollama LLM text structuring
/// </summary>
public class OllamaSettings
{
    /// <summary>
    /// Base URL for Ollama API
    /// </summary>
    [Required]
    [Url]
    public string BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>
    /// Name of the Ollama model to use (e.g., phi3:mini, llama3:8b)
    /// </summary>
    [Required]
    public string ModelName { get; set; } = "phi3";

    /// <summary>
    /// Timeout in seconds for Ollama API requests
    /// </summary>
    [Range(10, 600)]
    public int Timeout { get; set; } = 120;
}
