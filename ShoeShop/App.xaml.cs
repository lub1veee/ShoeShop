using Microsoft.EntityFrameworkCore;
using ShoeShop.Models;
using System.Configuration;
using System.Data;
using System.Windows;

namespace ShoeShop
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static ShoesShopContext Context;
        static App()
        {
            Context = new ShoesShopContext(new DbContextOptionsBuilder<ShoesShopContext>().
                UseSqlServer("Data Source=localhost;Initial Catalog=ShoesShop;Integrated Security=True;Trust Server Certificate=True").
                Options);
        }
    }

}
