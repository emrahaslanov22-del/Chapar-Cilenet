using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChaparCilnet.Models
{
    namespace ChaparCilnet.Models
    {
        public class LoginRequest
        {
            public string Type { get; set; } = "login";
            public string Username { get; set; } = "";
            public string Email { get; set; } = "";
        }
    }
}
