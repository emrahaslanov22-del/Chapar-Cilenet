using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChaparCilnet.Models
{
    public class OtpRequest
    {
        public string Type { get; set; } = "otp";
        public string Email { get; set; } = "";
        public string Code { get; set; } = "";
    }
}
