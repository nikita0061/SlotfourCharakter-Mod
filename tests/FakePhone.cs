using System.Collections.Generic;

// Simulated public contract, with no game or third-party assemblies.
namespace iFruitAddon2
{
    public delegate void AnswerHandler(iFruitContact contact);
    public class iFruitContact
    {
        public readonly string Name;
        public bool Active { get; set; }
        public event AnswerHandler Answered;
        public iFruitContact(string name) { Name=name; }
        public void Dial() => Answered?.Invoke(this);
    }

    public class CustomiFruit
    {
        public static CustomiFruit Current;
        public int Updates, CloseAfter;
        public List<iFruitContact> Contacts { get; } = new List<iFruitContact>();
        public CustomiFruit() { Current=this; }
        public void Update() { Updates++; }
        public void Close(int delay) { CloseAfter=delay; }
    }
}
