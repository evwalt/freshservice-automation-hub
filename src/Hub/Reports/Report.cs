namespace Hub;

public record Report(string Title, string Filter, string[] Columns, List<string[]> Rows);
