using NLog;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using NorthwindConsole.Model;
using System.ComponentModel.DataAnnotations;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using NLog.LayoutRenderers;
string path = Directory.GetCurrentDirectory() + "//nlog.config";

// create instance of Logger
var logger = LogManager.Setup().LoadConfigurationFromFile(path).GetCurrentClassLogger();

logger.Info("Program started");

do
{
  Console.WriteLine("c1) Display categories");
  Console.WriteLine("c2) Add category");
  Console.WriteLine("c3) Edit category");
  Console.WriteLine("c4) Delete category");
  Console.WriteLine("c5) Display Category and related products");
  Console.WriteLine("c6) Display all Categories and their related products");
  Console.WriteLine("p1) Display all products");
  Console.WriteLine("p2) Display product information");
  Console.WriteLine("p3) Add product");
  Console.WriteLine("p4) Edit product");
  Console.WriteLine("p5) Delete product");
  Console.WriteLine("Enter to quit");
  string? choice = Console.ReadLine();
  Console.Clear();
  logger.Info("Option {choice} selected", choice);

  if (choice == "c1")
  {
    // display categories
    var configuration = new ConfigurationBuilder()
            .AddJsonFile($"appsettings.json");

    var config = configuration.Build();

    var db = new DataContext();
    var query = db.Categories.OrderBy(p => p.CategoryName);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"{query.Count()} records returned");
    Console.ForegroundColor = ConsoleColor.Magenta;
    foreach (var item in query)
    {
      Console.WriteLine($"{item.CategoryName} - {item.Description}");
    }
    Console.ForegroundColor = ConsoleColor.White;
  }
  else if (choice == "c2")
  {
    // Add category
    Category category = new();
    Console.WriteLine("Enter Category Name:");
    category.CategoryName = Console.ReadLine()!;
    Console.WriteLine("Enter the Category Description:");
    category.Description = Console.ReadLine();
    ValidationContext context = new ValidationContext(category, null, null);
    List<ValidationResult> results = new List<ValidationResult>();

    var isValid = Validator.TryValidateObject(category, context, results, true);
    if (isValid)
    {
      var db = new DataContext();
      // check for unique name
      if (db.Categories.Any(c => c.CategoryName == category.CategoryName))
      {
        // generate validation error
        isValid = false;
        results.Add(new ValidationResult("Name exists", ["CategoryName"]));
      }
      else
      {
        db.Categories.Add(category);
        logger.Info("Category added at id "+category.CategoryId);
        db.SaveChanges();
      }
    }
    if (!isValid)
    {
      foreach (var result in results)
      {
        logger.Error($"{result.MemberNames.First()} : {result.ErrorMessage}");
      }
    }
  }
  else if (choice == "c3")
  {
    var db = new DataContext();
    Console.WriteLine("Enter the ID of the Category you would like to edit.");
    String? categoryId = Console.ReadLine();
    int.TryParse(categoryId, out int intCategoryId);
    if (db.Categories.Any(c => c.CategoryId == intCategoryId))
    {
      Category category = db.Categories.First(c => c.CategoryId == intCategoryId);
      String newValue;
      Console.WriteLine("If you leave a field blank, the field will be kept the same.");

      Console.WriteLine("Would you like to change the category's name? Current Name:"+category.CategoryName);
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ category.CategoryName = newValue; }
      Console.WriteLine("Would you like to change the category's description? Current Desc:"+category.Description);
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ category.Description = newValue; }

      ValidationContext context = new ValidationContext(category, null, null);
      List<ValidationResult> results = new List<ValidationResult>();
      var isValid = Validator.TryValidateObject(category, context, results, true);
      if (isValid)
      {
        // check for unique name
        if (db.Categories.Any(c => c.CategoryName == category.CategoryName && c.CategoryId != category.CategoryId))
        {
          // generate validation error
          isValid = false;
          if(db.Categories.Any(c => c.CategoryName == category.CategoryName))
          {
            results.Add(new ValidationResult("Another category has this name!", ["CategoryName"]));
          }
        }
        else
        {
          logger.Info($"Category at ID {category.CategoryId} Successfully Edited.");
          db.SaveChanges();
        }
      }
      if (!isValid)
      {
        foreach (var result in results)
        {
          logger.Error($"{result.MemberNames.First()} : {result.ErrorMessage}");
        }
      }
    }
    else{logger.Error("Category not found at Id "+categoryId);}
  }
  else if (choice == "c4")
  {
    var db = new DataContext();
    Console.WriteLine("Enter the ID of the Category you would like to delete.");
    String? categoryId = Console.ReadLine();
    int.TryParse(categoryId, out int intCategoryId);
    if (db.Categories.Any(c => c.CategoryId == intCategoryId))
    {
      if (db.Products.Any(c => c.CategoryId == intCategoryId))
      {
        Console.WriteLine("This category has corresponding products. If you delete this category, these products will be deleted.");
        Console.WriteLine("This will also delete any associated orders. Proceed Anyway? Y/N");
        choice = Console.ReadLine();
        if (choice == "Y")
        {
          //account for orphans (related products)
          List<Product> relatedProducts = [.. db.Products.Where(c => c.CategoryId == intCategoryId)];
          foreach (Product product in relatedProducts)
          {
            deleteRelatedOrders(product, db);
            db.Products.Remove(product);
            logger.Info($"Related Product at ID {product.ProductId} deleted.");
          }
          //delete category
          db.Categories.Remove(db.Categories.First(c => c.CategoryId == intCategoryId));
          db.SaveChanges();
          logger.Info($"Category at ID {intCategoryId} deleted.");
        }
        else
        {
          if (choice != "N"){logger.Error("Input not recognized.");}
          logger.Info("Deletion aborted.");
        }
      }
      else
      {
        logger.Info($"Category {categoryId} has no related products. Safely deleting.");
        db.Categories.Remove(db.Categories.First(c => c.CategoryId == intCategoryId));
        db.SaveChanges();
      }
    }
    else{logger.Error("Category not found at Id "+categoryId);}
  }
  else if (choice == "c5")
  {
    var db = new DataContext();
    var query = db.Categories.OrderBy(p => p.CategoryId);

    Console.WriteLine("Select the category whose products you want to display:");
    Console.ForegroundColor = ConsoleColor.DarkRed;
    foreach (var item in query)
    {
      Console.WriteLine($"{item.CategoryId}) {item.CategoryName}");
    }
    Console.ForegroundColor = ConsoleColor.White;
    int id = int.Parse(Console.ReadLine()!);
    Console.Clear();
    logger.Info($"CategoryId {id} selected");
    Category category = db.Categories.Include("Products").FirstOrDefault(c => c.CategoryId == id)!;
    Console.WriteLine($"{category.CategoryName} - {category.Description}");
    foreach (Product p in category.Products.Where(p => !p.Discontinued))
    {
      Console.WriteLine($"\t{p.ProductName}");
    }
  }
  else if (choice == "c6")
  {
    var db = new DataContext();
    var query = db.Categories.Include("Products").OrderBy(p => p.CategoryId);
    foreach (var item in query)
    {
      Console.WriteLine($"{item.CategoryName}");
      foreach (Product p in item.Products.Where(p => !p.Discontinued))
      {
        Console.WriteLine($"\t{p.ProductName}");
      }
    }
  }
  else if (choice == "p1")
  {
    var db = new DataContext();
    Console.WriteLine("Would you like to include discontinued Products? Y/N");
    choice = Console.ReadLine();
    if (choice == "N")
    {
      foreach (var item in db.Products.Where(p => !p.Discontinued))
      {
        Console.WriteLine($"{item.ProductName}");
      }
    }
    else
    {
      if(choice != "Y"){logger.Error("Input not recognized. Including discontinued Products.");}
      foreach (var item in db.Products)
      {
        if (item.Discontinued)
        {
          Console.ForegroundColor = ConsoleColor.DarkRed;
          Console.WriteLine($"{item.ProductName}");
          Console.ForegroundColor = ConsoleColor.White;
        }
        else
        {
          Console.WriteLine($"{item.ProductName}");
        }
      }
    }
  }
  else if (choice == "p2")
  {
    var db = new DataContext();
    Console.WriteLine("Enter the ID of the Product you would like to view.");
    String? productId = Console.ReadLine();
    int.TryParse(productId, out int intProductId);
    if (db.Products.Any(c => c.ProductId == intProductId))
    {
      Product product = db.Products.First(p => p.ProductId==intProductId);
      Console.WriteLine(product.ProductName);
      Console.WriteLine("ID: "+product.ProductId);
      Console.WriteLine("Supplier: "+db.Suppliers.First(s => s.SupplierId==product.SupplierId).CompanyName+" (ID "+product.SupplierId+")");
      Console.WriteLine("Category: "+db.Categories.First(s => s.CategoryId==product.CategoryId).CategoryName+" (ID "+product.CategoryId+")");
      Console.WriteLine("Qunatity Per Unit: "+product.QuantityPerUnit);
      Console.WriteLine("Unit Price: "+product.UnitPrice);
      Console.WriteLine("Units in Stock: "+product.UnitsInStock);
      Console.WriteLine("Units on Order: "+product.UnitsOnOrder);
      Console.WriteLine("Reorder Level: "+product.ReorderLevel);
      Console.WriteLine("Discontinued: "+product.Discontinued);
    }
    else {logger.Error("Product not found at Id "+productId);}
  }
  else if (choice == "p3")
  {
    var db = new DataContext();
    Product product = new();
    Console.WriteLine("Enter the new product's name.");
    product.ProductName = Console.ReadLine()!;

    Console.WriteLine("Enter the new product's supplier by ID.");
    Console.WriteLine("Our suppliers are as follows:");
    Console.ForegroundColor = ConsoleColor.DarkRed;
    foreach (var item in db.Suppliers)
    {
      Console.WriteLine($"{item.SupplierId}) {item.CompanyName}");
    }
    Console.ForegroundColor = ConsoleColor.White;
    product.SupplierId = int.Parse(Console.ReadLine()!);

    Console.WriteLine("Enter the new product's category by ID.");
    Console.WriteLine("Our categories are as follows:");
    Console.ForegroundColor = ConsoleColor.DarkRed;
    foreach (var item in db.Categories)
    {
      Console.WriteLine($"{item.CategoryId}) {item.CategoryName}");
    }
    Console.ForegroundColor = ConsoleColor.White;
    product.CategoryId = int.Parse(Console.ReadLine()!);

    Console.WriteLine("What is the quantity provided per unit?");
    product.QuantityPerUnit = Console.ReadLine()!;
    Console.WriteLine("What is the product's unit price?");
    product.UnitPrice = decimal.Parse(Console.ReadLine()!);
    Console.WriteLine("How many units are currently supplied?");
    product.UnitsInStock = short.Parse(Console.ReadLine()!);

    ValidationContext context = new ValidationContext(product, null, null);
    List<ValidationResult> results = new List<ValidationResult>();
    var isValid = Validator.TryValidateObject(product, context, results, true);
    if (isValid)
    {
      // check for unique name and existing foreign keys
      if (db.Products.Any(c => c.ProductName == product.ProductName)||
      !db.Categories.Any(c => c.CategoryId == product.CategoryId)||
      !db.Suppliers.Any(c => c.SupplierId == product.SupplierId))
      {
        // generate validation error
        isValid = false;
        if(db.Products.Any(c => c.ProductName == product.ProductName))
        {
          results.Add(new ValidationResult("Name exists", ["ProductName"]));
        }
        if(!db.Categories.Any(c => c.CategoryId == product.CategoryId))
        {
          results.Add(new ValidationResult("Category not found!", ["CategoryId"]));
        }
        if(!db.Suppliers.Any(c => c.SupplierId == product.SupplierId))
        {
          results.Add(new ValidationResult("Supplier not found!", ["SupplierId"]));
        }
        
      }
      else
      {
        db.Products.Add(product);
        logger.Info("Product added at id "+product.ProductId);
        db.SaveChanges();
      }
    }
    if (!isValid)
    {
      foreach (var result in results)
      {
        logger.Error($"{result.MemberNames.First()} : {result.ErrorMessage}");
      }
    }

  }
  else if (choice == "p4")
  {
    var db = new DataContext();
    Console.WriteLine("Enter the ID of the Product you would like to edit.");
    String? productId = Console.ReadLine();
    int.TryParse(productId, out int intProductId);
    if (db.Products.Any(c => c.ProductId == intProductId))
    {
      Product product = db.Products.First(p => p.ProductId == intProductId);
      String newValue;
      Console.WriteLine("If you leave a field blank, the field will be kept the same.");
      Console.WriteLine("Would you like to change the product's name? Current Name:"+product.ProductName);
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ product.ProductName = newValue; }

      Console.WriteLine("Enter a CategoryId to chagne the product's category.");
      Console.WriteLine("Our categories are as follows:");
      Console.ForegroundColor = ConsoleColor.DarkRed;
      foreach (var item in db.Categories)
      {
        Console.WriteLine($"{item.CategoryId}) {item.CategoryName}");
      }
      Console.ForegroundColor = ConsoleColor.White;
      Console.WriteLine("The current category is "+product.CategoryId);
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ product.CategoryId = int.Parse(newValue); }

      Console.WriteLine("What is the new quantity provided per unit? Current value:"+product.QuantityPerUnit);
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ product.QuantityPerUnit = newValue; }
      Console.WriteLine("What is the product's new unit price? Current price: "+product.UnitPrice);
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ product.UnitPrice = decimal.Parse(newValue); }
      Console.WriteLine("How many units are currently supplied? Current value:"+product.UnitsInStock);
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ product.UnitsInStock = short.Parse(newValue); }
      Console.WriteLine("Would you like to discontinue the product? Type anything if yes, Hit enter if no.");
      newValue = Console.ReadLine()!;
      if(!newValue.IsNullOrEmpty()){ product.Discontinued = Boolean.Parse(newValue); }

      ValidationContext context = new ValidationContext(product, null, null);
      List<ValidationResult> results = new List<ValidationResult>();
      var isValid = Validator.TryValidateObject(product, context, results, true);
      if (isValid)
      {
        // check for unique name and existing foreign keys
        if (db.Products.Any(c => c.ProductName == product.ProductName && c.ProductId != product.ProductId)||
        !db.Categories.Any(c => c.CategoryId == product.CategoryId))
        {
          // generate validation error
          isValid = false;
          if(db.Products.Any(c => c.ProductName == product.ProductName))
          {
            results.Add(new ValidationResult("Another product has this name!", ["ProductName"]));
          }
          if(!db.Categories.Any(c => c.CategoryId == product.CategoryId))
          {
            results.Add(new ValidationResult("Category not found!", ["CategoryId"]));
          }
          
        }
        else
        {
          logger.Info($"Product at ID {product.ProductId} Successfully Edited.");
          db.SaveChanges();
        }
      }
      if (!isValid)
      {
        foreach (var result in results)
        {
          logger.Error($"{result.MemberNames.First()} : {result.ErrorMessage}");
        }
      }
    }
    else{logger.Error("Product not found at Id "+productId);}
  }
  else if (choice == "p5")
  {
    var db = new DataContext();
    Console.WriteLine("Enter the ID of the Product you would like to delete.");
    String? productId = Console.ReadLine();
    int.TryParse(productId, out int intProductId);
    if (db.Products.Any(c => c.ProductId == intProductId))
    {
      if(db.OrderDetails.Any(od => od.ProductId == intProductId)){Console.WriteLine("This product has been ordered before. Deleting it will remove these orders!");}
      if(db.Products.First(c => c.ProductId == intProductId).UnitsInStock!=0){Console.WriteLine("We still have units in stock. Deleting this product will remove them from the database!");}
      if(db.Products.First(c => c.ProductId == intProductId).UnitsOnOrder!=0){Console.WriteLine("This product is in an active order! Deleting it will cancel this order!");}
      Console.WriteLine("You may have wanted to discontinue the product instead.");
      Console.WriteLine("1) Abort Deletion");
      Console.WriteLine("2) Discontinue Product instead");
      Console.WriteLine("3) Proceed with Deletion");
      choice = Console.ReadLine();
      if (choice == "2")
      {
        logger.Info($"Product {productId} has been discontinued.");
        db.Products.First(c => c.ProductId == intProductId).Discontinued = true;
        db.SaveChanges();
      }
      else if (choice == "3")
      {
        //account for orphans (orderdetails > possibly related orders)
        deleteRelatedOrders(db.Products.First(c => c.ProductId == intProductId), db);
        logger.Info($"All related orders have been deleted.");
        //delete product
        db.Products.Remove(db.Products.First(c => c.ProductId == intProductId));
        logger.Info($"Product at {intProductId} deleted.");
        db.SaveChanges();
      }
      else
      {
        if(choice != "1"){logger.Error("Input not recognized.");}
        logger.Info("Deletion aborted.");
      }
    }
    else{logger.Error("Product not found at Id "+productId);}
  }
  else if (String.IsNullOrEmpty(choice))
  {
    break;
  }
  else
  {
    logger.Error($"Invalid choice - {choice}");
  }
  Console.WriteLine();
} while (true);

logger.Info("Program ended");


static void deleteRelatedOrders(Product product, DataContext db)
{
  //collect orderdetails
  List<OrderDetail> relatedOrderDetails = [.. db.OrderDetails.Where(c => c.ProductId == product.ProductId)];
  //collect orders
  List<Order> relatedOrders = new List<Order>();
  foreach (OrderDetail orderDetail in relatedOrderDetails)
  {
    foreach(Order order in db.Orders.Where(c => c.OrderId == orderDetail.OrderId))
    {
      relatedOrders.Add(order);
    }
  }
  //collect remaining orderdetails
  foreach(Order order in relatedOrders)
  {
    foreach (OrderDetail orderDetail in db.OrderDetails.Where(c => c.OrderId == order.OrderId))
    {
      relatedOrderDetails.Add(orderDetail);
    }
  }
  //delete orderdetails
  foreach(OrderDetail orderDetail in relatedOrderDetails)
  {
    db.OrderDetails.Remove(orderDetail);
  }
  //delete orders
  foreach(Order order in relatedOrders)
  {
    db.Orders.Remove(order);
  }
}
