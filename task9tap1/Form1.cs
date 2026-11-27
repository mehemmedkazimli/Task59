using System;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;

namespace task9tap1
{
    public partial class Form1 : Form
    {
        private int _selectedGradeId = 0;

        public Form1()
        {
            InitializeComponent();

            this.Load += Form1_Load;
            cmbStudents.SelectedIndexChanged += cmbStudents_SelectedIndexChanged;
            dgvGrades.SelectionChanged += dgvGrades_SelectionChanged;
            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
        }

        // Model1.Context.cs faylındakı DbContext sinfinin adını buraya yazın
        private DbContext CreateContext()
        {
            return new UniversityContext();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadStudents();
            LoadCourses();
            LoadGradesGrid();
            UpdateStudentAverage();
        }

        private void LoadStudents()
        {
            using (var ctx = CreateContext())
            {
                var db = (dynamic)ctx;
                var students = ((IQueryable<Student>)db.Students)
                    .OrderBy(s => s.StudentId)
                    .Select(s => new
                    {
                        s.StudentId,
                        AdSoyad = s.FirstName + " " + s.LastName
                    })
                    .ToList();

                cmbStudents.SelectedIndexChanged -= cmbStudents_SelectedIndexChanged;
                cmbStudents.DisplayMember = "AdSoyad";
                cmbStudents.ValueMember = "StudentId";
                cmbStudents.DataSource = students;
                cmbStudents.SelectedIndexChanged += cmbStudents_SelectedIndexChanged;
            }
        }

        private void LoadCourses()
        {
            using (var ctx = CreateContext())
            {
                var db = (dynamic)ctx;
                var courses = ((IQueryable<Cours>)db.Courses)
                    .OrderBy(c => c.CourseId)
                    .ToList();

                cmbCourses.DisplayMember = "CourseName";
                cmbCourses.ValueMember = "CourseId";
                cmbCourses.DataSource = courses;
            }
        }

        private void LoadGradesGrid()
        {
            using (var ctx = CreateContext())
            {
                var db = (dynamic)ctx;
                var rows = ((IQueryable<Grade>)db.Grades)
                    .Include(g => g.Student)
                    .Include(g => g.Cours)
                    .OrderByDescending(g => g.GradeId)
                    .Select(g => new
                    {
                        g.GradeId,
                        g.StudentId,
                        g.CourseId,
                        Telebe = g.Student.FirstName + " " + g.Student.LastName,
                        Fenn = g.Cours.CourseName,
                        Qiymet = g.Score
                    })
                    .ToList();

                dgvGrades.SelectionChanged -= dgvGrades_SelectionChanged;
                dgvGrades.DataSource = rows;
                dgvGrades.SelectionChanged += dgvGrades_SelectionChanged;

                if (dgvGrades.Columns["GradeId"] != null) dgvGrades.Columns["GradeId"].Visible = false;
                if (dgvGrades.Columns["StudentId"] != null) dgvGrades.Columns["StudentId"].Visible = false;
                if (dgvGrades.Columns["CourseId"] != null) dgvGrades.Columns["CourseId"].Visible = false;
            }
        }

        private void UpdateStudentAverage()
        {
            if (cmbStudents.SelectedValue == null || cmbStudents.SelectedValue is DataRowView)
            {
                lblAverage.Text = "Orta bal: Qiymət yoxdur";
                return;
            }

            int studentId = Convert.ToInt32(cmbStudents.SelectedValue);

            using (var ctx = CreateContext())
            {
                var db = (dynamic)ctx;
                var gradesQuery = ((IQueryable<Grade>)db.Grades)
                    .Where(g => g.StudentId == studentId);

                if (!gradesQuery.Any())
                {
                    lblAverage.Text = "Orta bal: Qiymət yoxdur";
                    return;
                }

                double? avg = gradesQuery.Average(g => (double?)g.Score);
                lblAverage.Text = avg.HasValue
                    ? $"Orta bal: {avg.Value:0.00}"
                    : "Orta bal: Qiymət yoxdur";
            }
        }

        private bool TryGetScore(out int score)
        {
            score = 0;
            if (!int.TryParse(txtScore.Text.Trim(), out score) || score < 0 || score > 100)
            {
                MessageBox.Show("Qiymət 0 ilə 100 arasında tam ədəd olmalıdır.");
                return false;
            }
            return true;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!TryGetScore(out int score)) return;
            if (cmbStudents.SelectedValue == null || cmbCourses.SelectedValue == null) return;

            try
            {
                using (var ctx = CreateContext())
                {
                    var db = (dynamic)ctx;
                    var grade = new Grade
                    {
                        StudentId = Convert.ToInt32(cmbStudents.SelectedValue),
                        CourseId = Convert.ToInt32(cmbCourses.SelectedValue),
                        Score = score
                    };

                    db.Grades.Add(grade);
                    ctx.SaveChanges();
                }

                txtScore.Clear();
                LoadGradesGrid();
                UpdateStudentAverage();
            }
            catch (DbUpdateException ex)
            {
                ShowDbError(ex);
            }
        }

        private void dgvGrades_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvGrades.CurrentRow == null) return;
            if (dgvGrades.CurrentRow.Cells["GradeId"].Value == null) return;

            _selectedGradeId = Convert.ToInt32(dgvGrades.CurrentRow.Cells["GradeId"].Value);

            cmbStudents.SelectedIndexChanged -= cmbStudents_SelectedIndexChanged;
            cmbStudents.SelectedValue = Convert.ToInt32(dgvGrades.CurrentRow.Cells["StudentId"].Value);
            cmbStudents.SelectedIndexChanged += cmbStudents_SelectedIndexChanged;

            cmbCourses.SelectedValue = Convert.ToInt32(dgvGrades.CurrentRow.Cells["CourseId"].Value);
            txtScore.Text = dgvGrades.CurrentRow.Cells["Qiymet"].Value.ToString();

            UpdateStudentAverage();
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (_selectedGradeId == 0)
            {
                MessageBox.Show("Əvvəlcə cədvəldən qiymət seçin.");
                return;
            }
            if (!TryGetScore(out int score)) return;

            try
            {
                using (var ctx = CreateContext())
                {
                    var db = (dynamic)ctx;
                    Grade grade = db.Grades.Find(_selectedGradeId);
                    if (grade == null)
                    {
                        MessageBox.Show("Qiymət tapılmadı.");
                        return;
                    }

                    grade.StudentId = Convert.ToInt32(cmbStudents.SelectedValue);
                    grade.CourseId = Convert.ToInt32(cmbCourses.SelectedValue);
                    grade.Score = score;

                    ctx.SaveChanges();
                }

                LoadGradesGrid();
                UpdateStudentAverage();
            }
            catch (DbUpdateException ex)
            {
                ShowDbError(ex);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedGradeId == 0)
            {
                MessageBox.Show("Əvvəlcə silmək üçün qiymət seçin.");
                return;
            }

            try
            {
                using (var ctx = CreateContext())
                {
                    var db = (dynamic)ctx;
                    Grade grade = db.Grades.Find(_selectedGradeId);
                    if (grade != null)
                    {
                        db.Grades.Remove(grade);
                        ctx.SaveChanges();
                    }
                }

                _selectedGradeId = 0;
                txtScore.Clear();
                LoadGradesGrid();
                UpdateStudentAverage();
            }
            catch (DbUpdateException ex)
            {
                ShowDbError(ex);
            }
        }

        private void cmbStudents_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateStudentAverage();
        }

        private void ShowDbError(DbUpdateException ex)
        {
            var sql = ex.InnerException?.InnerException as SqlException;
            if (sql != null)
            {
                if (sql.Number == 547)
                    MessageBox.Show("Xarici açar və ya məhdudiyyət (CHECK / FK) xətası baş verdi.");
                else if (sql.Number == 2627 || sql.Number == 2601)
                    MessageBox.Show("Təkrarlanan qeyd məhdudiyyəti pozulub.");
                else
                    MessageBox.Show(sql.Message);
            }
            else
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}