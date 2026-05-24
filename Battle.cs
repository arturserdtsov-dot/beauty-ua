using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class Battle
    {
        [Key]
        public int Id { get; set; }

        public string Title { get; set; } 
        public string Description { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public int MasterAId { get; set; }
        [ForeignKey("MasterAId")]
        public virtual MasterProfile MasterA { get; set; }

        public string? WorkAImageUrl { get; set; } 
        public int VotesA { get; set; } = 0; 

        public int MasterBId { get; set; }
        [ForeignKey("MasterBId")]
        public virtual MasterProfile MasterB { get; set; }

        public string? WorkBImageUrl { get; set; } 
        public int VotesB { get; set; } = 0; 

        public bool IsFinished { get; set; } = false;
    }
}