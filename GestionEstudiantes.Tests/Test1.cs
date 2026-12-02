
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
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

        // Método auxiliar para hacer clic cuando el elemento esté libre
        private void HacerClicCuandoEsteDisponible(
            By localizador,
            WebDriverWait espera)
        {
            espera.Until(d =>
            {
                try
                {
                    IWebElement elemento = d.FindElement(localizador);

                    if (!elemento.Displayed || !elemento.Enabled)
                        return false;

                    // Llevar el elemento al centro de la pantalla
                    ((IJavaScriptExecutor)d).ExecuteScript(
                        "arguments[0].scrollIntoView({block:'center', inline:'center'});",
                        elemento
                    );

                    // Comprobar si otro elemento está bloqueando el clic
                    bool estaLibre = (bool)((IJavaScriptExecutor)d)
                        .ExecuteScript(
                            @"
                            const elemento = arguments[0];
                            const rect = elemento.getBoundingClientRect();

                            const x = rect.left + rect.width / 2;
                            const y = rect.top + rect.height / 2;

                            const elementoDebajo = document.elementFromPoint(x, y);

                            return elementoDebajo === elemento ||
                                   elemento.contains(elementoDebajo);
                            ",
                            elemento
                        );

                    if (!estaLibre)
                        return false;

                    // Realizar el clic normal de Selenium
                    elemento.Click();

                    return true;
                }
                catch (ElementClickInterceptedException)
                {
                    return false;
                }
                catch (StaleElementReferenceException)
                {
                    return false;
                }
            });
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
                TimeSpan.FromSeconds(15)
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

            // Esperar a que aparezca el estudiante recién creado
            espera.Until(d =>
                d.FindElements(
                    By.XPath("//tr[td[contains(.,'" + matricula + "')]]")
                ).Count > 0
            );

            // Entrar a editar el estudiante
            IWebElement fila = espera.Until(d =>
                d.FindElement(
                    By.XPath("//tr[td[contains(.,'" + matricula + "')]]")
                )
            );

            HacerClicCuandoEsteDisponible(
                By.XPath(
                    "//tr[td[contains(.,'" + matricula + "')]]//a[contains(.,'Edit')]"
                ),
                espera
            );

            // Esperar a que cargue el formulario
            IWebElement nombre = espera.Until(d =>
            {
                IWebElement campo = d.FindElement(By.Id("Nombre"));

                return campo.Displayed && campo.Enabled
                    ? campo
                    : null;
            });

            // Modificar el nombre
            nombre.Clear();
            nombre.SendKeys("Estudiante Editado");

            // Modificar el apellido
            IWebElement apellido = driver.FindElement(By.Id("Apellido"));
            apellido.Clear();
            apellido.SendKeys("Selenium Test");

            // Guardar los cambios: esperar a que Save esté disponible
            HacerClicCuandoEsteDisponible(
                By.CssSelector("input[type='submit'][value='Save']"),
                espera
            );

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

            // Obtener la dirección del enlace Delete
            IWebElement enlaceEliminar = fila.FindElement(
                By.LinkText("Delete")
            );

            string urlEliminar = enlaceEliminar.GetAttribute("href");

            Assert.IsFalse(
                string.IsNullOrEmpty(urlEliminar),
                "No se encontró la dirección de eliminación."
            );

            // Abrir la página de confirmación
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

            // Esperar la redirección a la página principal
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
