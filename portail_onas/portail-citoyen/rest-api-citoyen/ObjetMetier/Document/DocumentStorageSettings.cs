namespace ObjetMetier.Document
{
    public class DocumentStorageSettings
    {
        public string RootPath { get; set; }
        public int MaxFileSizeMb { get; set; } = 20;
    }
}
