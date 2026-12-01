using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;
using System;
using System.IO;
using System.Linq;

namespace GestionEstudiantes.Tests
{
    [TestClass]
    public class PruebasNavegacion
    {
        private const string Url = "http://localhost:5219/";

        private IWebDriver driver = null!;

        public TestContext TestContext { get; set; } = null!;

        // Iniciar el navegador antes de cada prueba
        [TestInitialize]
        public void IniciarNavegador()
        {
            driver = new EdgeDriver();
        }

        // Tomar una captura y cerrar el navegador después de cada prueba
        [TestCleanup]
        public void GuardarCaptura()
        {
            if (driver == null)
                return;

            try
            {
                string carpeta = Path.GetFullPath(
                    Path.Combine(
                        AppContext.BaseDirectory,
                        "..", "..", "..", "Capturas"
                    )
                );

                Directory.CreateDirectory(carpeta);

                string nombrePrueba = string.Concat(
                    TestContext.TestName.Select(c =>
                        Path.GetInvalidFileNameChars().Contains(c)
                            ? '_'
                            : c
                    )
                );

                string ruta = Path.Combine(
                    carpeta,
                    nombrePrueba + ".png"
                );

                Screenshot captura =
                    ((ITakesScreenshot)driver).GetScreenshot();

                captura.SaveAsFile(ruta);
            }
            finally
            {
                driver.Quit();
                driver.Dispose();
            }
        }

        // Método auxiliar para iniciar sesión
        private void IniciarSesion()
        {
            // Abrir la página principal, que muestra el login
            driver.Navigate().GoToUrl(Url);

            driver.FindElement(By.Id("Correo"))
                .SendKeys("selenium@test.com");

            driver.FindElement(By.Id("Password"))
                .SendKeys("Selenium123");

            driver.FindElement(
                By.CssSelector("button[type='submit']")
            ).Click();

            WebDriverWait espera = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(10)
            );

            espera.Until(d =>
                d.Url.Contains("/Estudiantes/Index")
            );
        }

        // PRUEBA 1: Abrir la aplicación
        [TestMethod]
        public void AbrirAplicacion_GestionEstudiantes()
        {
            driver.Navigate().GoToUrl(Url);

            Assert.IsTrue(
                driver.Url.Contains("localhost:5219"),
                "La aplicación no se abrió correctamente."
            );
        }

        // PRUEBA 2: Iniciar sesión con credenciales válidas
        [TestMethod]
        public void IniciarSesion_ConCredencialesValidas()
        {
            IniciarSesion();

            Assert.IsTrue(
                driver.Url.Contains("/Estudiantes"),
                "No se pudo iniciar sesión con credenciales válidas."
            );
        }

        // PRUEBA 3: Rechazar una contraseña incorrecta
        [TestMethod]
        public void IniciarSesion_ConContrasenaIncorrecta()
        {
            driver.Navigate().GoToUrl(Url + "Account/Login");

            driver.FindElement(By.Id("Correo"))
                .SendKeys("selenium@test.com");

            driver.FindElement(By.Id("Password"))
                .SendKeys("Incorrecta123");

            driver.FindElement(
                By.CssSelector("button[type='submit']")
            ).Click();

            WebDriverWait espera = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(10)
            );

            bool mensajeErrorVisible = espera.Until(d =>
                d.FindElements(
                    By.CssSelector(".validation-summary-errors")
                ).Any(e =>
                    e.Displayed &&
                    !string.IsNullOrWhiteSpace(e.Text)
                )
            );

            Assert.IsTrue(
                mensajeErrorVisible,
                "No se mostró el mensaje de credenciales incorrectas."
            );
        }

        // PRUEBA 4: Registrar un estudiante con datos válidos
        [TestMethod]
        public void RegistrarEstudiante_ConDatosValidos()
        {
            IniciarSesion();

            driver.FindElement(By.LinkText("Create New")).Click();

            driver.FindElement(By.Id("Nombre"))
                .SendKeys("Estudiante");

            driver.FindElement(By.Id("Apellido"))
                .SendKeys("Selenium");

            driver.FindElement(By.Id("Matricula"))
                .SendKeys("202600999");

            driver.FindElement(By.Id("Correo"))
                .SendKeys("selenium.estudiante@test.com");

            driver.FindElement(By.Id("Carrera"))
                .SendKeys("Desarrollo de Software");

            driver.FindElement(
                By.CssSelector("input[type='submit'][value='Create']")
            ).Click();

            WebDriverWait espera = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(10)
            );

            bool estudianteRegistrado = espera.Until(d =>
                d.FindElements(
                    By.XPath("//td[contains(.,'202600999')]")
                ).Count > 0
            );

            Assert.IsTrue(
                estudianteRegistrado,
                "El estudiante no apareció en el listado."
            );
        }

        // PRUEBA 5: Editar un estudiante con datos válidos

        [TestMethod]
        public void EditarEstudiante_ConDatosValidos()
        {
            IniciarSesion();

            WebDriverWait espera = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(10)
            );

            // Crear un estudiante exclusivo para esta prueba
            string matricula = "2026" +
                DateTime.Now.ToString("MMddHHmmssfff");

            driver.FindElement(By.LinkText("Create New")).Click();

            driver.FindElement(By.Id("Nombre"))
                .SendKeys("Estudiante");

            driver.FindElement(By.Id("Apellido"))
                .SendKeys("ParaEditar");

            driver.FindElement(By.Id("Matricula"))
                .SendKeys(matricula);

            driver.FindElement(By.Id("Correo"))
                .SendKeys("editar" + matricula + "@test.com");

            driver.FindElement(By.Id("Carrera"))
                .SendKeys("Desarrollo de Software");

            driver.FindElement(
                By.CssSelector("input[type='submit'][value='Create']")
            ).Click();

            // Buscar el estudiante recién creado
            IWebElement fila = espera.Until(d =>
                d.FindElement(
                    By.XPath("//tr[td[contains(.,'" + matricula + "')]]")
                )
            );

            // Entrar a editar
            fila.FindElement(By.LinkText("Edit")).Click();

            IWebElement nombre = driver.FindElement(By.Id("Nombre"));
            nombre.Clear();
            nombre.SendKeys("Estudiante Editado");

            IWebElement apellido = driver.FindElement(By.Id("Apellido"));
            apellido.Clear();
            apellido.SendKeys("Selenium Test");

            driver.FindElement(
                By.CssSelector("input[type='submit'][value='Save']")
            ).Click();

            // Comprobar que los cambios se guardaron
            bool estudianteEditado = espera.Until(d =>
                d.FindElements(
                    By.XPath(
                        "//tr[td[contains(.,'" + matricula + "')] and " +
                        "td[contains(.,'Estudiante Editado')] and " +
                        "td[contains(.,'Selenium Test')]]"
                    )
                ).Count > 0
            );

            Assert.IsTrue(
                estudianteEditado,
                "Los cambios del estudiante no se guardaron correctamente."
            );
        }


        // PRUEBA 6: Eliminar un estudiante con datos válidos


        [TestMethod]
        public void EliminarEstudiante_ConDatosValidos()
        {
            IniciarSesion();

            WebDriverWait espera = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(10)
            );

            string matricula = "2026" +
                DateTime.Now.ToString("MMddHHmmssfff");

            // Crear un estudiante de prueba
            driver.FindElement(By.LinkText("Create New")).Click();

            driver.FindElement(By.Id("Nombre"))
                .SendKeys("Estudiante");

            driver.FindElement(By.Id("Apellido"))
                .SendKeys("ParaEliminar");

            driver.FindElement(By.Id("Matricula"))
                .SendKeys(matricula);

            driver.FindElement(By.Id("Correo"))
                .SendKeys("eliminar" + matricula + "@test.com");

            driver.FindElement(By.Id("Carrera"))
                .SendKeys("Desarrollo de Software");

            driver.FindElement(
                By.CssSelector("input[type='submit'][value='Create']")
            ).Click();

            // Esperar a que aparezca el estudiante
            IWebElement fila = espera.Until(d =>
                d.FindElement(
                    By.XPath(
                        "//tr[td[contains(.,'" + matricula + "')]]"
                    )
                )
            );

            // Obtener la dirección del enlace Delete de esa fila
            IWebElement enlaceEliminar = fila.FindElement(
                By.LinkText("Delete")
            );

            string urlEliminar = enlaceEliminar.GetAttribute("href");

            Assert.IsFalse(
                string.IsNullOrEmpty(urlEliminar),
                "No se encontró la dirección de eliminación."
            );

            // Abrir directamente la página de confirmación
            driver.Navigate().GoToUrl(urlEliminar);

            espera.Until(d =>
                d.PageSource.Contains(
                    "Are you sure you want to delete this?"
                )
            );

            Assert.IsTrue(
                driver.PageSource.Contains(
                    "Are you sure you want to delete this?"
                ),
                "No se abrió la página de confirmación."
            );

            // Confirmar la eliminación enviando el formulario
            IWebElement formulario = espera.Until(d =>
                d.FindElement(By.TagName("form"))
            );

            formulario.Submit();

            // Comprobar que el estudiante fue eliminado
            espera.Until(d =>
                d.FindElements(
                    By.XPath("//td[contains(.,'" + matricula + "')]")
                ).Count == 0
            );

            Assert.IsTrue(
                driver.FindElements(
                    By.XPath("//td[contains(.,'" + matricula + "')]")
                ).Count == 0,
                "El estudiante no fue eliminado correctamente."
            );
        }



        // PRUEBA 7: Cerrar sesión y comprobar que el acceso esté protegido
        [TestMethod]
        public void CerrarSesion_ConUsuarioAutenticado()
        {
            // Iniciar sesión
            IniciarSesion();

            WebDriverWait espera = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(10)
            );

            // Localizar el botón Cerrar sesión
            IWebElement botonCerrarSesion = espera.Until(d =>
                d.FindElement(
                    By.XPath("//button[contains(.,'Cerrar sesión')]")
                )
            );

            // Cerrar sesión
            botonCerrarSesion.Click();

            // La aplicación redirige a la página principal
            espera.Until(d =>
                d.Url.TrimEnd('/') == Url.TrimEnd('/')
            );

            // Verificar que aparezca el enlace Iniciar sesión
            bool sesionCerrada = espera.Until(d =>
                d.FindElements(
                    By.LinkText("Iniciar sesión")
                ).Any(e => e.Displayed)
            );

            Assert.IsTrue(
                sesionCerrada,
                "La sesión no se cerró correctamente."
            );

            // Intentar acceder nuevamente al módulo de estudiantes
            driver.Navigate().GoToUrl(Url + "Estudiantes/Index");

            // Verificar que el sistema solicite autenticación
            bool accesoBloqueado = espera.Until(d =>
                d.Url.Contains("/Account/Login")
            );

            Assert.IsTrue(
                accesoBloqueado,
                "El usuario pudo acceder a estudiantes después de cerrar sesión."
            );
        }
    }
}
