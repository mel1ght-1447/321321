using System;

namespace GreenhouseSecurity
{
    public record EventRecord(int Code, DateTime Time, string Tab, string Text)
    {
        public override string ToString()
        {
            return Code + "," + Time.ToString("dd-MM-yyyy HH:mm:ss") + "," + Tab + ",\"" + Text.Replace("\"", "\"\"") + "\"";
        }
    }
}
