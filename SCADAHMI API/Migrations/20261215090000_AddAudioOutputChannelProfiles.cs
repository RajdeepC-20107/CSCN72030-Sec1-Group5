using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SCADAHMI_API.Data;

#nullable disable

namespace SCADAHMI_API.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261215090000_AddAudioOutputChannelProfiles")]
public partial class AddAudioOutputChannelProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AudioOutputChannelProfiles",
            columns: table => new
            {
                Uid = table.Column<string>(type: "TEXT", maxLength: 768, nullable: false),
                CoreAudioUid = table.Column<string>(type: "TEXT", nullable: false),
                ChannelIndex = table.Column<int>(type: "INTEGER", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                OutputChannels = table.Column<int>(type: "INTEGER", nullable: false),
                ProfileJson = table.Column<string>(type: "TEXT", nullable: false),
                IsActiveOutput = table.Column<bool>(type: "INTEGER", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AudioOutputChannelProfiles", x => x.Uid));
    }


    protected override void BuildTargetModel(ModelBuilder modelBuilder)
            {
    #pragma warning disable 612, 618
                modelBuilder.HasAnnotation("ProductVersion", "10.0.14");
    
                modelBuilder.Entity("SCADAHMI_API.Data.ApiEvent", b =>
                    {
                        b.Property<long>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("INTEGER");
    
                        b.Property<string>("Error")
                            .HasColumnType("TEXT");
    
                        b.Property<DateTimeOffset>("OccurredAt")
                            .HasColumnType("TEXT");
    
                        b.Property<string>("RequestId")
                            .IsRequired()
                            .HasColumnType("TEXT");
    
                        b.Property<string>("RequestJson")
                            .IsRequired()
                            .HasColumnType("TEXT");
    
                        b.Property<string>("RequestType")
                            .IsRequired()
                            .HasColumnType("TEXT");
    
                        b.Property<string>("ResponseJson")
                            .HasColumnType("TEXT");
    
                        b.Property<int>("StatusCode")
                            .HasColumnType("INTEGER");
    
                        b.Property<bool>("Success")
                            .HasColumnType("INTEGER");
    
                        b.Property<int>("Version")
                            .HasColumnType("INTEGER");
    
                        b.HasKey("Id");
    
                        b.ToTable("ApiEvents");
                    });
    
                modelBuilder.Entity("SCADAHMI_API.Data.AudioOutputChannelProfile", b =>
                    {
                        b.Property<string>("Uid")
                            .HasMaxLength(768)
                            .HasColumnType("TEXT");
    
                        b.Property<string>("CoreAudioUid")
                            .IsRequired()
                            .HasColumnType("TEXT");
    
                        b.Property<int>("ChannelIndex")
                            .HasColumnType("INTEGER");
    
                        b.Property<string>("Name")
                            .IsRequired()
                            .HasColumnType("TEXT");
    
                        b.Property<int>("OutputChannels")
                            .HasColumnType("INTEGER");
    
                        b.Property<string>("ProfileJson")
                            .IsRequired()
                            .HasColumnType("TEXT");
    
                        b.Property<DateTimeOffset>("UpdatedAt")
                            .HasColumnType("TEXT");
    
                        b.Property<bool>("IsActiveOutput")
                            .HasColumnType("INTEGER");
    
                        b.HasKey("Uid");
    
                        b.ToTable("AudioOutputChannelProfiles");
                    });
    
                modelBuilder.Entity("SCADAHMI_API.Data.CommandEvent", b =>
                    {
                        b.Property<long>("Id")
                            .ValueGeneratedOnAdd()
                            .HasColumnType("INTEGER");
    
                        b.Property<string>("ArgsJson")
                            .HasColumnType("TEXT");
    
                        b.Property<bool>("VersionChanged")
                            .HasColumnType("INTEGER");
    
                        b.Property<string>("CommandType")
                            .IsRequired()
                            .HasColumnType("TEXT");
    
                        b.Property<DateTimeOffset>("OccurredAt")
                            .HasColumnType("TEXT");
    
                        b.Property<int>("Version")
                            .HasColumnType("INTEGER");
    
                        b.HasKey("Id");
    
                        b.ToTable("CommandEvents");
                    });
    #pragma warning restore 612, 618
            }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "AudioOutputChannelProfiles");
}
