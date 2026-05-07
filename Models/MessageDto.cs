using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChaparCilnet.Models
{
    public class MessageDto
    {
        public string Type { get; set; } = "message";
        public string FromUsername { get; set; } = string.Empty;
        public string ToUsername { get; set; } = string.Empty;
        public string? TextContent { get; set; }
        public string? FileName { get; set; }
        public int? MessageType { get; set; } = 1; 
        public string? FilePath { get; set; }
        public byte[]? VoiceContent { get; set; }
        public int? VoiceDurationSec { get; set; }
    }
}
