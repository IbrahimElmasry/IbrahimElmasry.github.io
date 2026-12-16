using System.Text.Json.Serialization;

namespace PortfolioApp.Models;

public sealed class Project
{
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Description { get; set; } = "";
    public string Period { get; set; } = "";
    public string Role { get; set; } = "";
    public string Problem { get; set; } = "";
    public string Solution { get; set; } = "";
    public string Result { get; set; } = "";
    public string[] Features { get; set; } = [];
    public string ImageUrl { get; set; } = "";
    public string ImageAlt { get; set; } = "";
    public string Architecture { get; set; } = "";
    public string[] Highlights { get; set; } = [];
    public string[] Tags { get; set; } = [];
    public string[] TechStack { get; set; } = [];
    public string GithubUrl { get; set; } = "";
    public string DemoUrl { get; set; } = "";
    public string LiveUrl { get; set; } = "";
    public bool Featured { get; set; }
    public bool Published { get; set; } = true;
    public int SortOrder { get; set; }

    [JsonIgnore]
    public string EffectiveDemoUrl => !string.IsNullOrWhiteSpace(DemoUrl) ? DemoUrl : LiveUrl;
}
