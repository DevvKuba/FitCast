using Microsoft.ML.Data;

namespace FitCast.Api.ML.Models
{
    public class TrainerRevenuePrediction
    {
        [ColumnName("Score")]
        public float PredictedRevenue { get; set; }
    }
}
