public class Task
{
    public int Id { get; set; }
    required public string Title { set; get; }
    public string? Content { set; get; }
    public string? Status { set; get; }
    public string? Owner { get; set; }
    public DateTime CreatedAt { get; set; }
}