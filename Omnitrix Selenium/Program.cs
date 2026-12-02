// See https://aka.ms/new-console-template for more information

using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using System.Net;

Console.WriteLine("Pruebas automatizadas del Omnitrix");
Console.Write("Introduce la URL de tu aplicación: ");

baseUrl = (args.Length > 0 ? args[0] : Console.ReadLine() ?? "")
    .Trim().TrimEnd('/');

if (string.IsNullOrWhiteSpace(baseUrl))
{
    Console.WriteLine("Tienes que introducir una URL válida");
    return;
}

Directory.CreateDirectory(reportFolder);
Directory.CreateDirectory(screenshotFolder);

var options = new ChromeOptions();
options.AddArgument("--start-maximized");
options.AcceptInsecureCertificates = true;

driver = new ChromeDriver(options);
wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));

RunTest("Login - Credenciales correctas", LoginPositive);
RunTest("Login - Credenciales incorrectas", LoginNegative);
RunTest("Login - Campos vacíos", LoginBoundary);

RunTest("Registro - Crear alienígena", CreatePositive);
RunTest("Registro - Nombre duplicado", CreateNegative);
RunTest("Registro - Longitud máxima permitida", CreateBoundary);

RunTest("Consulta - Buscar alienígena", SearchPositive);
RunTest("Consulta - Alienígena inexistente", SearchNegative);
RunTest("Consulta - Búsqueda vacía", SearchBoundary);

RunTest("Actualización - Modificar alienígena", UpdatePositive);
RunTest("Actualización - Campos obligatorios", UpdateNegative);
RunTest("Actualización - Longitud máxima", UpdateBoundary);

RunTest("Eliminación - Confirmar eliminación", DeletePositive);
RunTest("Eliminación - Cancelar eliminación", DeleteNegative);
RunTest("Eliminación - Identificador inexistente", DeleteBoundary);

driver.Quit();

GenerateReport();

Console.WriteLine("\nPRUEBAS FINALIZADAS");
Console.WriteLine($"Aprobadas: {results.Count(r => r.Passed)}");
Console.WriteLine($"Fallidas: {results.Count(r => !r.Passed)}");
Console.WriteLine($"Reporte: {reportFolder}");
Console.WriteLine($"Capturas: {screenshotFolder}");

partial class Program
{
    static IWebDriver driver;
    static WebDriverWait wait;
    static string baseUrl = "";

    static string reportFolder = Path.Combine(
        Directory.GetCurrentDirectory(), "Reports");

    static string screenshotFolder = Path.Combine(
        Directory.GetCurrentDirectory(), "Screenshots");

    static List<(string Name, bool Passed, string Detail, string Screenshot)> results = new();
    static void RunTest(string name, Action test)
    {
        Console.WriteLine($"\nEjecutando: {name}");

        bool passed = false;
        string detail = "";

        try
        {
            test();
            passed = true;
            detail = "Prueba ejecutada correctamente.";
            Console.WriteLine("APROBADA");
        }
        catch (Exception ex)
        {
            detail = ex.Message;
            Console.WriteLine("FALLIDA: " + ex.Message);
        }

        string fileName = string.Concat(name
            .Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

        string screenshot = Path.Combine(
            screenshotFolder,
            fileName + ".png");

        try
        {
            ((ITakesScreenshot)driver).GetScreenshot().SaveAsFile(screenshot);
        }
        catch
        {
            screenshot = "";
        }

        results.Add((name, passed, detail, screenshot));
    }
    static void OpenLogin()
    {
        driver.Navigate().GoToUrl(baseUrl);
        WaitFor(d => d.FindElement(By.Id("login")).Displayed);
    }

    static void Login()
    {
        OpenLogin();

        driver.FindElement(By.Id("usuario")).SendKeys("admin");
        driver.FindElement(By.Id("password")).SendKeys("123456");
        driver.FindElement(By.Id("loginButton")).Click();

        WaitFor(d => d.FindElement(By.Id("dashboard")).Displayed);
    }

    static void LoginPositive()
    {
        Login();

        Check(driver.FindElement(By.Id("dashboard")).Displayed,
            "No se pudo iniciar sesión.");
    }

    static void LoginNegative()
    {
        OpenLogin();

        driver.FindElement(By.Id("usuario")).SendKeys("incorrecto");
        driver.FindElement(By.Id("password")).SendKeys("incorrecto");
        driver.FindElement(By.Id("loginButton")).Click();

        WaitFor(d => d.FindElement(By.Id("loginMessage"))
            .Text.Contains("incorrectos"));

        Check(driver.FindElement(By.Id("login")).Displayed,
            "El sistema permitió el acceso.");
    }

    static void LoginBoundary()
    {
        OpenLogin();

        driver.FindElement(By.Id("loginButton")).Click();

        Check(driver.FindElement(By.Id("login")).Displayed,
            "El sistema no mantuvo el formulario de acceso.");
    }

    static void CreateAlien(string name, string power)
    {
        driver.FindElement(By.Id("nombre")).SendKeys(name);
        driver.FindElement(By.Id("poder")).SendKeys(power);
        driver.FindElement(By.Id("saveButton")).Click();
    }

    static void CreatePositive()
    {
        Login();

        string name = "Alien_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuego");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        Check(driver.FindElement(By.Id("alienList")).Text.Contains(name),
            "No se registró el alienígena.");
    }

    static void CreateNegative()
    {
        Login();

        string name = "Duplicado_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuego");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        CreateAlien(name, "Hielo");

        WaitFor(d => d.FindElement(By.Id("mensaje"))
            .Text.Contains("Ya existe"));

        Check(driver.FindElement(By.Id("mensaje")).Text.Contains("Ya existe"),
            "No se rechazó el nombre duplicado.");
    }

    static void CreateBoundary()
    {
        Login();

        string name = Guid.NewGuid().ToString("N").PadRight(50, 'A');
        string power = new string('P', 100);

        CreateAlien(name, power);

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        Check(driver.FindElement(By.Id("alienList")).Text.Contains(name),
            "No se aceptaron los valores en el límite permitido.");
    }

    static void SearchPositive()
    {
        Login();

        string name = "Buscar_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Velocidad");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        var search = driver.FindElement(By.Id("searchInput"));
        search.SendKeys(name);

        driver.FindElement(By.Id("searchButton")).Click();

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        Check(driver.FindElement(By.Id("alienList")).Text.Contains(name),
            "No se encontró el alienígena");
    }

    static void SearchNegative()
    {
        Login();

        var search = driver.FindElement(By.Id("searchInput"));
        search.SendKeys("AlienInexistente_" + Guid.NewGuid().ToString("N"));

        driver.FindElement(By.Id("searchButton")).Click();

        WaitFor(d => d.FindElement(By.Id("alienList")).Text == "");

        Check(driver.FindElement(By.Id("alienList")).Text == "",
            "La búsqueda devolvió ciertos resultados inesperados");
    }

    static void SearchBoundary()
    {
        Login();

        string name = "Todos_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuerza");

        var search = driver.FindElement(By.Id("searchInput"));
        search.Clear();

        driver.FindElement(By.Id("searchButton")).Click();

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        Check(driver.FindElement(By.Id("alienList")).Text.Contains(name),
            "La búsqueda vacía no mostró todos los registros");
    }

    static void UpdatePositive()
    {
        Login();

        string name = "Editar_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuego");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        driver.FindElement(By.XPath(
            $"//div[@class='alien'][.//strong[text()='{name}']]//button[text()='Editar']"))
            .Click();

        var nameInput = driver.FindElement(By.Id("nombre"));
        nameInput.Clear();
        nameInput.SendKeys(name + "_Nuevo");

        var powerInput = driver.FindElement(By.Id("poder"));
        powerInput.Clear();
        powerInput.SendKeys("Hielo");

        driver.FindElement(By.Id("saveButton")).Click();

        WaitFor(d => d.FindElement(By.Id("alienList"))
            .Text.Contains(name + "_Nuevo"));

        Check(driver.FindElement(By.Id("alienList"))
            .Text.Contains(name + "_Nuevo"),
            "No se actualizó el alienígena");
    }

    static void UpdateNegative()
    {
        Login();

        string name = "Validar_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuego");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        driver.FindElement(By.XPath(
            $"//div[@class='alien'][.//strong[text()='{name}']]//button[text()='Editar']"))
            .Click();

        var nameInput = driver.FindElement(By.Id("nombre"));
        nameInput.Clear();

        driver.FindElement(By.Id("saveButton")).Click();

        Check(driver.FindElement(By.Id("alienList")).Text.Contains(name),
            "Se ha modificado un registro con un campo obligatorio vacío");
    }

    static void UpdateBoundary()
    {
        Login();

        string name = "Limite_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuego");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        driver.FindElement(By.XPath(
            $"//div[@class='alien'][.//strong[text()='{name}']]//button[text()='Editar']"))
            .Click();

        string newName = new string('N', 50);
        string newPower = new string('P', 100);

        var nameInput = driver.FindElement(By.Id("nombre"));
        nameInput.Clear();
        nameInput.SendKeys(newName);

        var powerInput = driver.FindElement(By.Id("poder"));
        powerInput.Clear();
        powerInput.SendKeys(newPower);

        driver.FindElement(By.Id("saveButton")).Click();

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(newName));

        Check(driver.FindElement(By.Id("alienList")).Text.Contains(newName),
            "No se aceptaron los valores máximos");
    }

    static void DeletePositive()
    {
        Login();

        string name = "Eliminar_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuego");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        driver.FindElement(By.XPath(
            $"//div[@class='alien'][.//strong[text()='{name}']]//button[text()='Eliminar']"))
            .Click();

        driver.SwitchTo().Alert().Accept();

        WaitFor(d => !d.FindElement(By.Id("alienList")).Text.Contains(name));

        Check(!driver.FindElement(By.Id("alienList")).Text.Contains(name),
            "No se eliminó el alienígena");
    }

    static void DeleteNegative()
    {
        Login();

        string name = "Conservar_" + Guid.NewGuid().ToString("N")[..8];

        CreateAlien(name, "Fuego");

        WaitFor(d => d.FindElement(By.Id("alienList")).Text.Contains(name));

        driver.FindElement(By.XPath(
            $"//div[@class='alien'][.//strong[text()='{name}']]//button[text()='Eliminar']"))
            .Click();

        driver.SwitchTo().Alert().Dismiss();

        Check(driver.FindElement(By.Id("alienList")).Text.Contains(name),
            "El registro fue eliminado a pesar de intentar cancelarlo");
    }

    static void DeleteBoundary()
    {
        Login();

        string script = @"
            const done = arguments[0];
            fetch('/api/aliens/2147483647', {
                method: 'DELETE'
            }).then(response => done(response.status));
        ";

        var status = ((IJavaScriptExecutor)driver)
            .ExecuteAsyncScript(script);

        Check(Convert.ToInt32(status) == 404,
            "El sistema no rechazó el identificador inexistente");
    }

    static void WaitFor(Func<IWebDriver, bool> condition)
    {
        wait.Until(condition);
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    static void GenerateReport()
    {
        string html = @"
        <!DOCTYPE html>
        <html lang='es'>
        <head>
            <meta charset='UTF-8'>
            <title>Reporte de pruebas del Omnitrix</title>
            <style>
                body { font-family: Arial; margin: 30px; }
                table { border-collapse: collapse; width: 100%; }
                th, td { border: 1px solid #ccc; padding: 10px; text-align: left; }
                th { background: #222; color: white; }
                .pass { color: green; font-weight: bold; }
                .fail { color: red; font-weight: bold; }
            </style>
        </head>
        <body>
            <h1>Reporte de pruebas automatizadas - Omnitrix</h1>
            <p>Fecha: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + @"</p>
            <p>Total de pruebas: " + results.Count + @"</p>
            <p>Aprobadas: " + results.Count(r => r.Passed) + @"</p>
            <p>Fallidas: " + results.Count(r => !r.Passed) + @"</p>
            <table>
                <tr>
                    <th>Escenario</th>
                    <th>Resultado</th>
                    <th>Detalle</th>
                    <th>Captura</th>
                </tr>";

        foreach (var result in results)
        {
            string status = result.Passed ? "APROBADA" : "FALLIDA";
            string css = result.Passed ? "pass" : "fail";

            string screenshotLink = string.IsNullOrEmpty(result.Screenshot)
                ? "No disponible"
                : "<a href='../Screenshots/" +
                  Uri.EscapeDataString(Path.GetFileName(result.Screenshot)) +
                  "'>Ver captura</a>";

            html += "<tr>" +
                "<td>" + WebUtility.HtmlEncode(result.Name) + "</td>" +
                "<td class='" + css + "'>" + status + "</td>" +
                "<td>" + WebUtility.HtmlEncode(result.Detail) + "</td>" +
                "<td>" + screenshotLink + "</td>" +
                "</tr>";
        }

        html += "</table></body></html>";

        File.WriteAllText(Path.Combine(reportFolder, "index.html"), html);
    }
}