// ARCHIVO: UcUsuarios.cs
// La pestaña «Usuarios» (solo para el administrador): permite crear usuarios nuevos con su rol y activar o desactivar
// a los existentes.
// Cada persona debe tener su propio usuario; así se sabe quién hizo cada registro.
using System.Data;
using MySql.Data.MySqlClient;

namespace ComedorSantaAna;

// Pantalla del administrador para crear usuarios nuevos y activar o desactivar a los existentes.
public class UcUsuarios : UcBase
{
    readonly TextBox txtNombres = new TextBox();
    readonly TextBox txtApellidos = new TextBox();
    readonly TextBox txtUsuario = new TextBox();
    readonly TextBox txtClave = new TextBox { UseSystemPasswordChar = true };
    readonly ComboBox cmbRol = Ui.Combo();
    readonly DataGridView grid = Ui.Grid();

    // Esta parte arma la pantalla: lista de usuarios, formulario para crear uno y botón de activar / desactivar.
    // También limita cuántas letras se pueden escribir en cada caja.
    public UcUsuarios()
    {
        // Opciones de rol: la persona ve el nombre en español, pero por debajo se guarda el texto interno del rol.
        cmbRol.Items.Add(new Item(Roles.Admin, "Administrador"));
        cmbRol.Items.Add(new Item(Roles.Asis, "Encargado de asistencia"));
        cmbRol.Items.Add(new Item(Roles.Inv, "Encargado de inventario"));
        // Por defecto aparece «Encargado de asistencia».
        cmbRol.SelectedIndex = 1;
        txtNombres.MaxLength = 60; txtApellidos.MaxLength = 80; txtUsuario.MaxLength = 30; txtClave.MaxLength = 64;

        grid.DataBindingComplete += (s, e) =>
        {
            // El «Id» es un número interno: se oculta.
            if (grid.Columns.Contains("Id")) grid.Columns["Id"].Visible = false;
        };

        Controls.Add(grid);
        Controls.Add(Ui.Fila(Ui.Campo("", Ui.Btn("Activar / desactivar el usuario seleccionado", CambiarEstado))));
        Controls.Add(Ui.Fila(
            Ui.Campo("Nombres", txtNombres, 140),
            Ui.Campo("Apellidos", txtApellidos, 140),
            Ui.Campo("Usuario", txtUsuario, 120),
            Ui.Campo("Contraseña (mín. 6)", txtClave, 130),
            Ui.Campo("Rol", cmbRol, 170),
            Ui.Campo("", Ui.Btn("Crear usuario", Crear))));
        Controls.Add(Ui.Titulo("Usuarios"));
    }

    // Muestra todos los usuarios con su nombre, rol y si están activos.
    public override void Cargar() => Ui.Seguro(() =>
    {
        // Trae todos los usuarios; «IF(activo = 1, ...)» convierte el 1 o 0 de la base en el texto «Activo» o
        // «Inactivo».
        grid.DataSource = Db.Tabla(
            @"SELECT id_usuario AS Id, CONCAT(nombres, ' ', apellidos) AS Nombre, nombre_usuario AS Usuario,
                     rol AS Rol, IF(activo = 1, 'Activo', 'Inactivo') AS Estado
              FROM usuario ORDER BY id_usuario");
    });

    // Botón «Crear usuario»: revisa los datos y guarda el usuario nuevo.
    void Crear()
    {
        // Revisa que nombres y apellidos sean solo letras, y que el usuario use únicamente letras, números, punto y
        // guiones (así no se aceptan textos peligrosos).
        string error = Validar.Nombre("Nombres", txtNombres.Text, 60)
                    ?? Validar.Nombre("Apellidos", txtApellidos.Text, 80)
                    ?? Validar.Usuario(txtUsuario.Text);
        if (error != null)
        {
            Ui.Error(error);
            return;
        }
        // Revisa que la contraseña tenga entre 6 y 64 caracteres.
        if (txtClave.Text.Length < 6)
        {
            Ui.Error("La contraseña debe tener al menos 6 caracteres.");
            return;
        }
        if (txtClave.Text.Length > 64)
        {
            Ui.Error("La contraseña no puede tener más de 64 caracteres.");
            return;
        }

        try
        {
            // Guarda el usuario. La contraseña no se guarda tal cual, sino convertida en un código secreto.
            Db.Ejecutar(
                "INSERT INTO usuario (nombres, apellidos, nombre_usuario, contrasena_hash, rol) VALUES (@n, @a, @u, @h, @r)",
                ("@n", txtNombres.Text.Trim()), ("@a", txtApellidos.Text.Trim()), ("@u", txtUsuario.Text.Trim()),
                ("@h", Seguridad.Sha256(txtClave.Text)), ("@r", ((Item)cmbRol.SelectedItem).Id));
        }
        // Si el nombre de usuario ya existe, avisa en lugar de mostrar un error técnico.
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            Ui.Error("Ese nombre de usuario ya existe.");
            return;
        }

        // Se limpia el formulario para poder crear otro usuario, se avisa y se actualiza la lista.
        txtNombres.Clear(); txtApellidos.Clear(); txtUsuario.Clear(); txtClave.Clear();
        Ui.Info("Usuario creado.");
        Cargar();
    }

    // Botón «Activar / desactivar»: cambia el estado del usuario seleccionado. Un usuario inactivo ya no puede
    // ingresar.
    // Nadie puede desactivarse a sí mismo, para no quedarse sin acceso.
    void CambiarEstado()
    {
        if (grid.CurrentRow == null) { Ui.Error("Selecciona un usuario de la lista."); return; }
        int id = Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);
        // Se lee si el usuario estaba activo antes del clic.
        bool estabaActivo = grid.CurrentRow.Cells["Estado"].Value.ToString() == "Activo";

        if (id == Sesion.Id && estabaActivo)
        {
            Ui.Error("No puedes desactivar tu propio usuario.");
            return;
        }
        // Se invierte el estado: si estaba activo pasa a inactivo, y viceversa («estabaActivo ? 0 : 1»).
        Db.Ejecutar("UPDATE usuario SET activo = @a WHERE id_usuario = @id", ("@a", estabaActivo ? 0 : 1), ("@id", id));
        Cargar();
    }
}
