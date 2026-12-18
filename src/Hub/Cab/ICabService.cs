namespace Hub;

public interface ICabService
{
    Task<List<CabItem>> Get(DateTime from);
}
