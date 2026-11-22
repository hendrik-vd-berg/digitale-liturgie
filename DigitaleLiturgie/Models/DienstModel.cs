namespace GKU.DigitaleLiturgie.WebApp.Models;

public class DienstModel
{
    public DateTimeOffset? Tijdstip { get; internal set; }
    public string? KerkNaam { get; internal set; }
    public string? DagOmschrijving { get; internal set; }
    public string? Collecte { get; internal set; }
    public string? Thema { get; internal set; }
    public string? OrganistNaam { get; internal set; }
    public string? PredikantOmschrijving { get; internal set; }
    public string? PredikantNaam { get; internal set; }
    public string? Schriftlezing { get; internal set; }
    public string? Tekst { get; internal set; }
    public ICollection<LiturgieOnderdeelModel> Lezingen { get; } = [];
    public ICollection<LiturgieOnderdeelModel> Teksten { get; } = [];
    public ICollection<LiturgieOnderdeelModel> Liederen { get; } = [];
    public int? Id { get; internal set; }
    public int? DayId { get; internal set; }
    public ICollection<GKU.PortaalApi.Dto.AnnouncementDto> Afkondigingen { get; } = [];
    public bool AfkondigingenNietBeschikbaar { get; internal set; }
}
