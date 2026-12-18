namespace Hub;

public interface IReportService
{
    Task<Report> Get(string kind, long? group);
}
