using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChaparCilnet.UI
{
    public class Menu
    {
        public void ShowMenu()
        {
            Console.Clear();

            Console.ForegroundColor = ConsoleColor.DarkGreen;
            Console.WriteLine("\t\t\t\tChapar Securty Chat");
            Console.ResetColor();
            Console.WriteLine($@"

1 -> Show Users
2 -> Go Chat
3 -> Show Old Files
0 -> Exit Programing");
        }
        public int GetChoice()
        {
            Console.Write("Input: ");
            string input = Console.ReadLine();

            if (int.TryParse(input, out int choice))
            {
                return choice;
            }
            return -1;
        }
    }
}
