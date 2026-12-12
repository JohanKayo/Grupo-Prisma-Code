// ARCHIVO: UcNinos.cs
// La pestaña «Niños»: aquí se registra a cada niño del comedor, se busca por nombre en la lista y, solo el
// administrador, se da de baja.
namespace ComedorSantaAna;

// Pantalla para registrar niños nuevos, buscarlos por nombre y (solo el administrador) darlos de baja.
public class UcNinos : UcBase
{
    // Lista de cursos que se pueden elegir.
    static readonly string[] Cursos =
    {
        "1ro Primaria", "2do Primaria", "3ro Primaria", "4to Primaria", "5to Primaria", "6to Primaria",
        "1ro Secundaria", "2do Secundaria", "3ro Secundaria", "4to Secundaria", "5to Secundaria", "6to Secundaria"
    };

    readonly TextBox txtNombres = new TextBox();
    readonly TextBox txtAp = new TextBox();
    readonly TextBox txtAm = new TextBox();
    readonly TextBox txtBuscar = new TextBox();
    readonly DateTimePicker dtpNac = Ui.Fecha();
    readonly ComboBox cmbCurso = Ui.Combo();
    readonly DataGridView grid = Ui.Grid();

    // Esta parte arma la pantalla: formulario de registro arriba, buscador en el medio y lista de niños abajo.
    public UcNinos()
    {
        cmbCurso.Items.AddRange(Cursos);
        cmbCurso.SelectedIndex = 0;
        txtNombres.MaxLength = 60; txtAp.MaxLength = 40; txtAm.MaxLength = 40;
        dtpNac.Value = DateTime.Today.AddYears(-8);
        txtBuscar.TextChanged += (s, e) => Listar();
        grid.DataBindingComplete += (s, e) =>
        {
            if (grid.Columns.Contains("Id")) grid.Columns["Id"].Visible = false;
        };

        var filaBuscar = Ui.Fila(Ui.Campo("Buscar por nombre", txtBuscar, 260));
        if (Sesion.Rol == Roles.Admin)
            filaBuscar.Controls.Add(Ui.Campo("", Ui.Btn("Dar de baja al niño seleccionado", DarDeBaja)));

        Controls.Add(grid);        // lo que llena va primero
        Controls.Add(filaBuscar);
        Controls.Add(Ui.Fila(
            Ui.Campo("Nombres", txtNombres, 160),
            Ui.Campo("Apellido paterno", txtAp, 140),
            Ui.Campo("Apellido materno", txtAm, 140),
            Ui.Campo("Fecha de nacimiento", dtpNac, 120),
            Ui.Campo("Curso", cmbCurso, 130),
            Ui.Campo("", Ui.Btn("Guardar niño", Guardar))));
        Controls.Add(Ui.Titulo("Niños"));
    }

    public override void Cargar() => Listar();

    // Botón «Guardar niño»: revisa los datos escritos y, si todo está bien y el niño no existe todavía, lo registra.
    void Guardar()
    {
        string nombres = txtNombres.Text.Trim(), ap = txtAp.Text.Trim(), am = txtAm.Text.Trim();
        string error = Validar.Nombre("Nombres", nombres, 60)
                    ?? Validar.Nombre("Apellido paterno", ap, 40)
                    ?? Validar.Nombre("Apellido materno", am, 40, obligatorio: false);
        if (error != null)
        {
            Ui.Error(error);
            return;
        }
        DateTime nacimiento = dtpNac.Value.Date;
        if (nacimiento > DateTime.Today)
        {
            Ui.Error("La fecha de nacimiento no puede ser futura.");
            return;
        }
        if (nacimiento.Year < DateTime.Today.Year - 25)
        {
            Ui.Error("La fecha de nacimiento no es válida para un niño del comedor (más de 25 años).");
            return;
        }

        // RN1: un niño = un registro único
        long repetido = Convert.ToInt64(Db.Escalar(
            @"SELECT COUNT(*) FROM nino
              WHERE nombres = @n AND apellido_paterno = @ap AND IFNULL(apellido_materno, '') = @am AND fecha_nacimiento = @f",
            ("@n", nombres), ("@ap", ap), ("@am", am), ("@f", nacimiento)));
        if (repetido > 0)
        {
            Ui.Error("Ese niño ya está registrado (RN1). Si no aparece en la lista, puede estar dado de baja.");
            return;
        }

        Db.Ejecutar(
            @"INSERT INTO nino (id_usuario, nombres, apellido_paterno, apellido_materno, fecha_nacimiento, curso, fecha_registro)
              VALUES (@u, @n, @ap, @am, @f, @c, CURDATE())",
            ("@u", Sesion.Id), ("@n", nombres), ("@ap", ap),
            ("@am", am == "" ? null : am), ("@f", nacimiento), ("@c", cmbCurso.Text));

        txtNombres.Clear(); txtAp.Clear(); txtAm.Clear();
        Ui.Info("Niño registrado correctamente.");
        txtNombres.Focus();
        Listar();
    }

    // Botón «Dar de baja»: oculta al niño seleccionado de las listas, pero conserva todo su historial.
    void DarDeBaja()
    {
        if (grid.CurrentRow == null) { Ui.Error("Selecciona un niño de la lista."); return; }
        int id = Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);
        if (!Ui.Confirmar("¿Dar de baja a este niño? Su historial se conserva.")) return;
        Db.Ejecutar("UPDATE nino SET activo = 0 WHERE id_nino = @id", ("@id", id));
        Listar();
    }

    // Muestra los niños activos con su edad, curso y cantidad de asistencias, filtrados por lo escrito en el
    // buscador.
    void Listar() => Ui.Seguro(() =>
    {
        grid.DataSource = Db.Tabla(
            @"SELECT n.id_nino AS Id,
                     CONCAT(n.nombres, ' ', n.apellido_paterno, ' ', IFNULL(n.apellido_materno, '')) AS Nombre,
                     TIMESTAMPDIFF(YEAR, n.fecha_nacimiento, CURDATE()) AS Edad,
                     DATE_FORMAT(n.fecha_nacimiento, '%d/%m/%Y') AS Nacimiento,
                     n.curso AS Curso,
                     (SELECT COUNT(*) FROM asistencia a WHERE a.id_nino = n.id_nino) AS Asistencias
              FROM nino n
              WHERE n.activo = 1
                AND CONCAT(n.nombres, ' ', n.apellido_paterno, ' ', IFNULL(n.apellido_materno, '')) LIKE @q
              ORDER BY n.apellido_paterno, n.nombres",
            ("@q", "%" + txtBuscar.Text.Trim() + "%"));
    });
}
