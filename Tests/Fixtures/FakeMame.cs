using System;

namespace ArcadeCabinetUI.Tests.Fixtures
{
    internal static class FakeMame
    {
        public static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                return 0;
            }

            string command = args[0];
            if (command == "-listfull")
            {
                Console.WriteLine("galaga \"Galaga\"");
                Console.WriteLine("pacman \"Pac-Man\"");
                Console.WriteLine("pacmanu \"Pac-Man (Unemulated)\"");
                return 0;
            }

            if (command == "-listxml")
            {
                Console.WriteLine("<machine name=\"galaga\" cloneof=\"\" romof=\"\" isbios=\"no\" isdevice=\"no\">");
                Console.WriteLine("<driver status=\"good\" controls=\"good\" sound=\"good\" color=\"good\" graphic=\"good\" />");
                Console.WriteLine("</machine>");
                Console.WriteLine("<machine name=\"pacman\" cloneof=\"\" romof=\"\" isbios=\"no\" isdevice=\"no\">");
                Console.WriteLine("<driver status=\"good\" controls=\"good\" sound=\"good\" color=\"good\" graphic=\"good\" />");
                Console.WriteLine("</machine>");
                Console.WriteLine("<machine name=\"pacmanu\" cloneof=\"pacman\" romof=\"\" isbios=\"no\" isdevice=\"no\">");
                Console.WriteLine("<driver status=\"unemulated\" controls=\"preliminary\" sound=\"preliminary\" color=\"preliminary\" graphic=\"preliminary\" />");
                Console.WriteLine("</machine>");
                return 0;
            }

            if (command == "-listinfo")
            {
                return 0;
            }

            return 0;
        }
    }
}
