using Microsoft.AspNetCore.Identity;

using Group7LonghornBank.Utilities;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Seeding
{
    public static class SeedUsers
    {
        public async static Task<IdentityResult> SeedAllUsers(UserManager<AppUser> userManager, AppDbContext context)
        {
            // Values are hard-coded from Customers.csv and Employees.csv (the files are not
            // deployed to Azure). Passwords go through UserManager, which stores only a hash.
            List<AddUserModel> AllUsers = new List<AddUserModel>();

            // ----- Customers.csv (51 rows) -----

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "cbaker@freezing.co.uk",
                    Email = "cbaker@freezing.co.uk",
                    PhoneNumber = "5125571146",
                    FirstName = "Christopher",
                    MiddleInitial = "L",
                    LastName = "Baker",
                    Street = "1245 Lake Austin Blvd.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78733",
                    Birthday = new DateTime(1991, 2, 7),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "gazing",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "mb@aool.com",
                    Email = "mb@aool.com",
                    PhoneNumber = "2102678873",
                    FirstName = "Michelle",
                    MiddleInitial = null,
                    LastName = "Banks",
                    Street = "1300 Tall Pine Lane",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78261",
                    Birthday = new DateTime(1990, 6, 23),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "banquet",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "fd@aool.com",
                    Email = "fd@aool.com",
                    PhoneNumber = "8175659699",
                    FirstName = "Franco",
                    MiddleInitial = "V",
                    LastName = "Broccolo",
                    Street = "62 Browning Rd",
                    City = "Houston",
                    State = "TX",
                    Zip = "77019",
                    Birthday = new DateTime(1986, 5, 6),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "666666",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "wendy@ggmail.com",
                    Email = "wendy@ggmail.com",
                    PhoneNumber = "5125943222",
                    FirstName = "Wendy",
                    MiddleInitial = "L",
                    LastName = "Chang",
                    Street = "202 Bellmont Hall",
                    City = "Austin",
                    State = "TX",
                    Zip = "78713",
                    Birthday = new DateTime(1964, 12, 21),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "clover",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "limchou@yaho.com",
                    Email = "limchou@yaho.com",
                    PhoneNumber = "2107724599",
                    FirstName = "Lim",
                    MiddleInitial = null,
                    LastName = "Chou",
                    Street = "1600 Teresa Lane",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78266",
                    Birthday = new DateTime(1950, 6, 14),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "austin",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "Dixon@aool.com",
                    Email = "Dixon@aool.com",
                    PhoneNumber = "2142643255",
                    FirstName = "Shan",
                    MiddleInitial = "D",
                    LastName = "Dixon",
                    Street = "234 Holston Circle",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75208",
                    Birthday = new DateTime(1930, 5, 9),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "mailbox",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "louann@ggmail.com",
                    Email = "louann@ggmail.com",
                    PhoneNumber = "8172556749",
                    FirstName = "Lou Ann",
                    MiddleInitial = "K",
                    LastName = "Feeley",
                    Street = "600 S 8th Street W",
                    City = "Houston",
                    State = "TX",
                    Zip = "77010",
                    Birthday = new DateTime(1930, 2, 24),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "aggies",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "tfreeley@minntonka.ci.state.mn.us",
                    Email = "tfreeley@minntonka.ci.state.mn.us",
                    PhoneNumber = "8173255687",
                    FirstName = "Tesa",
                    MiddleInitial = "P",
                    LastName = "Freeley",
                    Street = "4448 Fairview Ave.",
                    City = "Houston",
                    State = "TX",
                    Zip = "77009",
                    Birthday = new DateTime(1935, 9, 1),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "raiders",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "mgar@aool.com",
                    Email = "mgar@aool.com",
                    PhoneNumber = "8176593544",
                    FirstName = "Margaret",
                    MiddleInitial = "L",
                    LastName = "Garcia",
                    Street = "594 Longview",
                    City = "Houston",
                    State = "TX",
                    Zip = "77003",
                    Birthday = new DateTime(1990, 7, 3),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "mustangs",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "chaley@thug.com",
                    Email = "chaley@thug.com",
                    PhoneNumber = "2148475583",
                    FirstName = "Charles",
                    MiddleInitial = "E",
                    LastName = "Haley",
                    Street = "One Cowboy Pkwy",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75261",
                    Birthday = new DateTime(1985, 9, 17),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "region",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "jeff@ggmail.com",
                    Email = "jeff@ggmail.com",
                    PhoneNumber = "5126978613",
                    FirstName = "Jeffrey",
                    MiddleInitial = "T",
                    LastName = "Hampton",
                    Street = "337 38th St.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(1995, 1, 23),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "hungry",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "wjhearniii@umch.edu",
                    Email = "wjhearniii@umch.edu",
                    PhoneNumber = "2148965621",
                    FirstName = "John",
                    MiddleInitial = "B",
                    LastName = "Hearn",
                    Street = "4225 North First",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75237",
                    Birthday = new DateTime(1994, 1, 8),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "logicon",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "hicks43@ggmail.com",
                    Email = "hicks43@ggmail.com",
                    PhoneNumber = "2105788965",
                    FirstName = "Anthony",
                    MiddleInitial = "J",
                    LastName = "Hicks",
                    Street = "32 NE Garden Ln., Ste 910",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78239",
                    Birthday = new DateTime(1990, 10, 6),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "doofus",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "bradsingram@mall.utexas.edu",
                    Email = "bradsingram@mall.utexas.edu",
                    PhoneNumber = "5124678821",
                    FirstName = "Brad",
                    MiddleInitial = "S",
                    LastName = "Ingram",
                    Street = "6548 La Posada Ct.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78736",
                    Birthday = new DateTime(1984, 4, 12),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "mother",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "mother.Ingram@aool.com",
                    Email = "mother.Ingram@aool.com",
                    PhoneNumber = "5124653365",
                    FirstName = "Todd",
                    MiddleInitial = "L",
                    LastName = "Jacobs",
                    Street = "4564 Elm St.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78731",
                    Birthday = new DateTime(1983, 4, 4),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "whimsical",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "victoria@aool.com",
                    Email = "victoria@aool.com",
                    PhoneNumber = "5129457399",
                    FirstName = "Victoria",
                    MiddleInitial = "M",
                    LastName = "Lawrence",
                    Street = "6639 Butterfly Ln.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78761",
                    Birthday = new DateTime(1961, 2, 3),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "nothing",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "lineback@flush.net",
                    Email = "lineback@flush.net",
                    PhoneNumber = "2102449976",
                    FirstName = "Erik",
                    MiddleInitial = "W",
                    LastName = "Lineback",
                    Street = "1300 Netherland St",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78293",
                    Birthday = new DateTime(1946, 9, 3),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "GoodFellow",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "elowe@netscrape.net",
                    Email = "elowe@netscrape.net",
                    PhoneNumber = "2105344627",
                    FirstName = "Ernest",
                    MiddleInitial = "S",
                    LastName = "Lowe",
                    Street = "3201 Pine Drive",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78279",
                    Birthday = new DateTime(1992, 2, 7),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "impede",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "luce_chuck@ggmail.com",
                    Email = "luce_chuck@ggmail.com",
                    PhoneNumber = "2106983548",
                    FirstName = "Chuck",
                    MiddleInitial = "B",
                    LastName = "Luce",
                    Street = "2345 Rolling Clouds",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78268",
                    Birthday = new DateTime(1942, 10, 25),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "LuceyDucey",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "mackcloud@pimpdaddy.com",
                    Email = "mackcloud@pimpdaddy.com",
                    PhoneNumber = "5124748138",
                    FirstName = "Jennifer",
                    MiddleInitial = "D",
                    LastName = "MacLeod",
                    Street = "2504 Far West Blvd.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78731",
                    Birthday = new DateTime(1965, 8, 6),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "cloudyday",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "liz@ggmail.com",
                    Email = "liz@ggmail.com",
                    PhoneNumber = "5124579845",
                    FirstName = "Elizabeth",
                    MiddleInitial = "P",
                    LastName = "Markham",
                    Street = "7861 Chevy Chase",
                    City = "Austin",
                    State = "TX",
                    Zip = "78732",
                    Birthday = new DateTime(1959, 4, 13),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "emarkbark",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "mclarence@aool.com",
                    Email = "mclarence@aool.com",
                    PhoneNumber = "8174955201",
                    FirstName = "Clarence",
                    MiddleInitial = "A",
                    LastName = "Martin",
                    Street = "87 Alcedo St.",
                    City = "Houston",
                    State = "TX",
                    Zip = "77045",
                    Birthday = new DateTime(1990, 1, 6),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "smartinmartin",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "smartinmartin.Martin@aool.com",
                    Email = "smartinmartin.Martin@aool.com",
                    PhoneNumber = "8178746718",
                    FirstName = "Gregory",
                    MiddleInitial = "R",
                    LastName = "Martinez",
                    Street = "8295 Sunset Blvd.",
                    City = "Houston",
                    State = "TX",
                    Zip = "77030",
                    Birthday = new DateTime(1987, 10, 9),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "looter",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "cmiller@mapster.com",
                    Email = "cmiller@mapster.com",
                    PhoneNumber = "8177458615",
                    FirstName = "Charles",
                    MiddleInitial = "R",
                    LastName = "Miller",
                    Street = "8962 Main St.",
                    City = "Houston",
                    State = "TX",
                    Zip = "77031",
                    Birthday = new DateTime(1984, 7, 21),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "chucky33",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "nelson.Kelly@aool.com",
                    Email = "nelson.Kelly@aool.com",
                    PhoneNumber = "5122926966",
                    FirstName = "Kelly",
                    MiddleInitial = "T",
                    LastName = "Nelson",
                    Street = "2601 Red River",
                    City = "Austin",
                    State = "TX",
                    Zip = "78703",
                    Birthday = new DateTime(1956, 7, 4),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "orange",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "jojoe@ggmail.com",
                    Email = "jojoe@ggmail.com",
                    PhoneNumber = "2143125897",
                    FirstName = "Joe",
                    MiddleInitial = "C",
                    LastName = "Nguyen",
                    Street = "1249 4th SW St.",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75238",
                    Birthday = new DateTime(1963, 1, 29),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "victorious",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "orielly@foxnets.com",
                    Email = "orielly@foxnets.com",
                    PhoneNumber = "2103450925",
                    FirstName = "Bill",
                    MiddleInitial = "T",
                    LastName = "O'Reilly",
                    Street = "8800 Gringo Drive",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78260",
                    Birthday = new DateTime(1983, 1, 7),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "billyboy",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "or@aool.com",
                    Email = "or@aool.com",
                    PhoneNumber = "2142345566",
                    FirstName = "Anka",
                    MiddleInitial = "L",
                    LastName = "Radkovich",
                    Street = "1300 Elliott Pl",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75260",
                    Birthday = new DateTime(1980, 3, 31),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "radicalone",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "megrhodes@freezing.co.uk",
                    Email = "megrhodes@freezing.co.uk",
                    PhoneNumber = "5123744746",
                    FirstName = "Megan",
                    MiddleInitial = "C",
                    LastName = "Rhodes",
                    Street = "4587 Enfield Rd.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78707",
                    Birthday = new DateTime(1944, 8, 12),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "gohorns",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "erynrice@aool.com",
                    Email = "erynrice@aool.com",
                    PhoneNumber = "5123876657",
                    FirstName = "Eryn",
                    MiddleInitial = "M",
                    LastName = "Rice",
                    Street = "3405 Rio Grande",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(1934, 8, 2),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "iloveme",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "jorge@hootmail.com",
                    Email = "jorge@hootmail.com",
                    PhoneNumber = "8178904374",
                    FirstName = "Jorge",
                    MiddleInitial = null,
                    LastName = "Rodriguez",
                    Street = "6788 Cotter Street",
                    City = "Houston",
                    State = "TX",
                    Zip = "77057",
                    Birthday = new DateTime(1989, 8, 11),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "greedy",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "ra@aoo.com",
                    Email = "ra@aoo.com",
                    PhoneNumber = "5128752943",
                    FirstName = "Allen",
                    MiddleInitial = "B",
                    LastName = "Rogers",
                    Street = "4965 Oak Hill",
                    City = "Austin",
                    State = "TX",
                    Zip = "78732",
                    Birthday = new DateTime(1967, 8, 27),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "familiar",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "st-jean@home.com",
                    Email = "st-jean@home.com",
                    PhoneNumber = "2104145678",
                    FirstName = "Olivier",
                    MiddleInitial = "M",
                    LastName = "Saint-Jean",
                    Street = "255 Toncray Dr.",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78292",
                    Birthday = new DateTime(1950, 7, 8),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "historical",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "ss34@ggmail.com",
                    Email = "ss34@ggmail.com",
                    PhoneNumber = "5123497810",
                    FirstName = "Sarah",
                    MiddleInitial = "J",
                    LastName = "Saunders",
                    Street = "332 Avenue C",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(1977, 10, 29),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "guiltless",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "willsheff@email.com",
                    Email = "willsheff@email.com",
                    PhoneNumber = "5124510084",
                    FirstName = "William",
                    MiddleInitial = "T",
                    LastName = "Sewell",
                    Street = "2365 51st St.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78709",
                    Birthday = new DateTime(1941, 4, 21),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "frequent",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "sheff44@ggmail.com",
                    Email = "sheff44@ggmail.com",
                    PhoneNumber = "5125479167",
                    FirstName = "Martin",
                    MiddleInitial = "J",
                    LastName = "Sheffield",
                    Street = "3886 Avenue A",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(1937, 11, 10),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "history",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "johnsmith187@aool.com",
                    Email = "johnsmith187@aool.com",
                    PhoneNumber = "2108321888",
                    FirstName = "John",
                    MiddleInitial = "A",
                    LastName = "Smith",
                    Street = "23 Hidden Forge Dr.",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78280",
                    Birthday = new DateTime(1954, 10, 26),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "squirrel",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "dustroud@mail.com",
                    Email = "dustroud@mail.com",
                    PhoneNumber = "2142346667",
                    FirstName = "Dustin",
                    MiddleInitial = "P",
                    LastName = "Stroud",
                    Street = "1212 Rita Rd",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75221",
                    Birthday = new DateTime(1932, 9, 1),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "snakes",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "ericstuart@aool.com",
                    Email = "ericstuart@aool.com",
                    PhoneNumber = "5128178335",
                    FirstName = "Eric",
                    MiddleInitial = "D",
                    LastName = "Stuart",
                    Street = "5576 Toro Ring",
                    City = "Austin",
                    State = "TX",
                    Zip = "78746",
                    Birthday = new DateTime(1930, 12, 28),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "landus",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "peterstump@hootmail.com",
                    Email = "peterstump@hootmail.com",
                    PhoneNumber = "8174560903",
                    FirstName = "Peter",
                    MiddleInitial = "L",
                    LastName = "Stump",
                    Street = "1300 Kellen Circle",
                    City = "Houston",
                    State = "TX",
                    Zip = "77018",
                    Birthday = new DateTime(1989, 8, 13),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "rhythm",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "tanner@ggmail.com",
                    Email = "tanner@ggmail.com",
                    PhoneNumber = "8174590929",
                    FirstName = "Jeremy",
                    MiddleInitial = "S",
                    LastName = "Tanner",
                    Street = "4347 Almstead",
                    City = "Houston",
                    State = "TX",
                    Zip = "77044",
                    Birthday = new DateTime(1982, 5, 21),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "kindly",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "taylordjay@aool.com",
                    Email = "taylordjay@aool.com",
                    PhoneNumber = "5124748452",
                    FirstName = "Allison",
                    MiddleInitial = "R",
                    LastName = "Taylor",
                    Street = "467 Nueces St.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(1960, 1, 8),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "instrument",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "TayTaylor@aool.com",
                    Email = "TayTaylor@aool.com",
                    PhoneNumber = "5124512631",
                    FirstName = "Rachel",
                    MiddleInitial = "K",
                    LastName = "Taylor",
                    Street = "345 Longview Dr.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(1975, 7, 27),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "arched",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "teefrank@hootmail.com",
                    Email = "teefrank@hootmail.com",
                    PhoneNumber = "8178765543",
                    FirstName = "Frank",
                    MiddleInitial = "J",
                    LastName = "Tee",
                    Street = "5590 Lavell Dr",
                    City = "Houston",
                    State = "TX",
                    Zip = "77004",
                    Birthday = new DateTime(1968, 4, 6),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "median",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "tuck33@ggmail.com",
                    Email = "tuck33@ggmail.com",
                    PhoneNumber = "2148471154",
                    FirstName = "Clent",
                    MiddleInitial = "J",
                    LastName = "Tucker",
                    Street = "312 Main St.",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75315",
                    Birthday = new DateTime(1978, 5, 19),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "approval",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "avelasco@yaho.com",
                    Email = "avelasco@yaho.com",
                    PhoneNumber = "2143985638",
                    FirstName = "Allen",
                    MiddleInitial = "G",
                    LastName = "Velasco",
                    Street = "679 W. 4th",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75207",
                    Birthday = new DateTime(1963, 10, 6),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "decorate",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "westj@pioneer.net",
                    Email = "westj@pioneer.net",
                    PhoneNumber = "2148475244",
                    FirstName = "Jake",
                    MiddleInitial = "T",
                    LastName = "West",
                    Street = "RR 3287",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75323",
                    Birthday = new DateTime(1993, 10, 14),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "grover",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "louielouie@aool.com",
                    Email = "louielouie@aool.com",
                    PhoneNumber = "2145650098",
                    FirstName = "Louis",
                    MiddleInitial = "L",
                    LastName = "Winthorpe",
                    Street = "2500 Padre Blvd",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75220",
                    Birthday = new DateTime(1952, 5, 31),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "sturdy",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "rwood@voyager.net",
                    Email = "rwood@voyager.net",
                    PhoneNumber = "5124545242",
                    FirstName = "Reagan",
                    MiddleInitial = "B",
                    LastName = "Wood",
                    Street = "447 Westlake Dr.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78746",
                    Birthday = new DateTime(1992, 4, 24),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "decorous",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "dman@wdwebsolutions.com",
                    Email = "dman@wdwebsolutions.com",
                    PhoneNumber = "5556409287",
                    FirstName = "Derek",
                    MiddleInitial = null,
                    LastName = "Dreibrodt",
                    Street = "423 Brentwood Dr",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(2001, 1, 1),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "nasus123",
                RoleName = "Customer"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "jman@outlook.com",
                    Email = "jman@outlook.com",
                    PhoneNumber = "5558471234",
                    FirstName = "Jacob",
                    MiddleInitial = null,
                    LastName = "Foster",
                    Street = "700 Fancy St",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = new DateTime(2000, 9, 1),
                    UserType = UserType.Customer,
                    IsActive = true
                },
                Password = "pres4baseball",
                RoleName = "Customer"
            });

            // ----- Employees.csv (22 rows) -----

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "t.jacobs@longhornbank.neet",
                    Email = "t.jacobs@longhornbank.neet",
                    PhoneNumber = "8176593544",
                    FirstName = "Todd",
                    MiddleInitial = "L",
                    LastName = "Jacobs",
                    Street = "4564 Elm St.",
                    City = "Houston",
                    State = "TX",
                    Zip = "77003",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "society",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "e.rice@longhornbank.neet",
                    Email = "e.rice@longhornbank.neet",
                    PhoneNumber = "2148475583",
                    FirstName = "Eryn",
                    MiddleInitial = "M",
                    LastName = "Rice",
                    Street = "3405 Rio Grande",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75261",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "ricearoni",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "b.ingram@longhornbank.neet",
                    Email = "b.ingram@longhornbank.neet",
                    PhoneNumber = "5126978613",
                    FirstName = "Brad",
                    MiddleInitial = "S",
                    LastName = "Ingram",
                    Street = "6548 La Posada Ct.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "ingram45",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "a.taylor@longhornbank.neet",
                    Email = "a.taylor@longhornbank.neet",
                    PhoneNumber = "2148965621",
                    FirstName = "Allison",
                    MiddleInitial = "R",
                    LastName = "Taylor",
                    Street = "467 Nueces St.",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75237",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "nostalgic",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "g.martinez@longhornbank.neet",
                    Email = "g.martinez@longhornbank.neet",
                    PhoneNumber = "2105788965",
                    FirstName = "Gregory",
                    MiddleInitial = "R",
                    LastName = "Martinez",
                    Street = "8295 Sunset Blvd.",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78239",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "fungus",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "m.sheffield@longhornbank.neet",
                    Email = "m.sheffield@longhornbank.neet",
                    PhoneNumber = "5124678821",
                    FirstName = "Martin",
                    MiddleInitial = "J",
                    LastName = "Sheffield",
                    Street = "3886 Avenue A",
                    City = "Austin",
                    State = "TX",
                    Zip = "78736",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "longhorns",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "j.macleod@longhornbank.neet",
                    Email = "j.macleod@longhornbank.neet",
                    PhoneNumber = "5124653365",
                    FirstName = "Jennifer",
                    MiddleInitial = "D",
                    LastName = "MacLeod",
                    Street = "2504 Far West Blvd.",
                    City = "Austin",
                    State = "TX",
                    Zip = "78731",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "smitty",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "j.tanner@longhornbank.neet",
                    Email = "j.tanner@longhornbank.neet",
                    PhoneNumber = "5129457399",
                    FirstName = "Jeremy",
                    MiddleInitial = "S",
                    LastName = "Tanner",
                    Street = "4347 Almstead",
                    City = "Austin",
                    State = "TX",
                    Zip = "78761",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "tanman",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "m.rhodes@longhornbank.neet",
                    Email = "m.rhodes@longhornbank.neet",
                    PhoneNumber = "2102449976",
                    FirstName = "Megan",
                    MiddleInitial = "C",
                    LastName = "Rhodes",
                    Street = "4587 Enfield Rd.",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78293",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "countryrhodes",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "e.stuart@longhornbank.neet",
                    Email = "e.stuart@longhornbank.neet",
                    PhoneNumber = "2105344627",
                    FirstName = "Eric",
                    MiddleInitial = "F",
                    LastName = "Stuart",
                    Street = "5576 Toro Ring",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78279",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "stewboy",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "l.chung@longhornbank.neet",
                    Email = "l.chung@longhornbank.neet",
                    PhoneNumber = "2106983548",
                    FirstName = "Lisa",
                    MiddleInitial = "N",
                    LastName = "Chung",
                    Street = "234 RR 12",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78268",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "lisssa",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "l.swanson@longhornbank.neet",
                    Email = "l.swanson@longhornbank.neet",
                    PhoneNumber = "5124748138",
                    FirstName = "Leon",
                    MiddleInitial = null,
                    LastName = "Swanson",
                    Street = "245 River Rd",
                    City = "Austin",
                    State = "TX",
                    Zip = "78731",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "swansong",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "w.loter@longhornbank.neet",
                    Email = "w.loter@longhornbank.neet",
                    PhoneNumber = "5124579845",
                    FirstName = "Wanda",
                    MiddleInitial = "K",
                    LastName = "Loter",
                    Street = "3453 RR 3235",
                    City = "Austin",
                    State = "TX",
                    Zip = "78732",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "lottery",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "j.white@longhornbank.neet",
                    Email = "j.white@longhornbank.neet",
                    PhoneNumber = "8174955201",
                    FirstName = "Jason",
                    MiddleInitial = "M",
                    LastName = "White",
                    Street = "12 Valley View",
                    City = "Houston",
                    State = "TX",
                    Zip = "77045",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "evanescent",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "w.montgomery@longhornbank.neet",
                    Email = "w.montgomery@longhornbank.neet",
                    PhoneNumber = "8178746718",
                    FirstName = "Wilda",
                    MiddleInitial = "K",
                    LastName = "Montgomery",
                    Street = "210 Blanco Dr",
                    City = "Houston",
                    State = "TX",
                    Zip = "77030",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "monty3",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "h.morales@longhornbank.neet",
                    Email = "h.morales@longhornbank.neet",
                    PhoneNumber = "8177458615",
                    FirstName = "Hector",
                    MiddleInitial = "N",
                    LastName = "Morales",
                    Street = "4501 RR 140",
                    City = "Houston",
                    State = "TX",
                    Zip = "77031",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "hecktour",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "m.rankin@longhornbank.neet",
                    Email = "m.rankin@longhornbank.neet",
                    PhoneNumber = "5122926966",
                    FirstName = "Mary",
                    MiddleInitial = "T",
                    LastName = "Rankin",
                    Street = "340 Second St",
                    City = "Austin",
                    State = "TX",
                    Zip = "78703",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "rankmary",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "l.walker@longhornbank.neet",
                    Email = "l.walker@longhornbank.neet",
                    PhoneNumber = "2143125897",
                    FirstName = "Larry",
                    MiddleInitial = "G",
                    LastName = "Walker",
                    Street = "9 Bison Circle",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75238",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "walkamile",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "g.chang@longhornbank.neet",
                    Email = "g.chang@longhornbank.neet",
                    PhoneNumber = "2103450925",
                    FirstName = "George",
                    MiddleInitial = "M",
                    LastName = "Chang",
                    Street = "9003 Joshua St",
                    City = "San Antonio",
                    State = "TX",
                    Zip = "78260",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "changalang",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "g.gonzalez@longhornbank.neet",
                    Email = "g.gonzalez@longhornbank.neet",
                    PhoneNumber = "2142345566",
                    FirstName = "Gwen",
                    MiddleInitial = "J",
                    LastName = "Gonzalez",
                    Street = "103 Manor Rd",
                    City = "Dallas",
                    State = "TX",
                    Zip = "75260",
                    Birthday = null,
                    UserType = UserType.Employee,
                    IsActive = true
                },
                Password = "offbeat",
                RoleName = "Employee"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "dman@longhornbank.neet",
                    Email = "dman@longhornbank.neet",
                    PhoneNumber = "5556409287",
                    FirstName = "Derek",
                    MiddleInitial = null,
                    LastName = "Dreibrodt",
                    Street = "423 Brentwood Dr",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "nasus123",
                RoleName = "Admin"
            });

            AllUsers.Add(new AddUserModel()
            {
                User = new AppUser()
                {
                    UserName = "jman@longhornbank.neet",
                    Email = "jman@longhornbank.neet",
                    PhoneNumber = "5558471234",
                    FirstName = "Jacob",
                    MiddleInitial = null,
                    LastName = "Foster",
                    Street = "700 Fancy St",
                    City = "Austin",
                    State = "TX",
                    Zip = "78705",
                    Birthday = null,
                    UserType = UserType.Admin,
                    IsActive = true
                },
                Password = "pres4baseball",
                RoleName = "Admin"
            });

            //create flag to help with errors
            String errorFlag = "Start";

            //create an identity result
            IdentityResult result = IdentityResult.Success;
            try
            {
                foreach (AddUserModel aum in AllUsers)
                {
                    errorFlag = aum.User.Email;
                    result = await Utilities.AddUser.AddUserWithRoleAsync(aum, userManager, context);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding the user with email: "
                    + errorFlag, ex);
            }

            return result;
        }
    }
}
