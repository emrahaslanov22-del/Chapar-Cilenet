using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChaparCilnet.Models
{
    public class UserDto
    {
        public string Username { get; set; }
        public string Status { get; set; }
        public int UnreadCount { get; set; }
    }
}
