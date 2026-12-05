using FitCast.Api.DTOs;
using FitCast.Api.Interfaces.Helpers;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.ML.Helpers;
using FitCast.Api.ML.Interfaces;
using FitCast.Api.ML.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FitCast.Api.Controllers
{
    [Authorize(Roles = "Trainer")]
    public class MLPredictionController(
        IMLPredictionService predictionService,
        IMLModelTrainingService trainingService,
        IUnitOfWork unitOfWork,
        ICurrentUserAccessor currentUserAccessor
        ) : BaseAPIController
    {
        [HttpGet("trainAndPredictRevenue")]
        public async Task<ActionResult<ApiResponseDto<PredictionResultDto>>> TrainModelAndPredictRevenueAsync()
        {
            try
            {
                var trainerId = currentUserAccessor.GetUserId();
                var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(trainerId);

                var allRecords = await unitOfWork.TrainerDailyRevenueRepository.GetAllRevenueRecordsForTrainerAsync(trainerId);

                var fullMonthRecords = unitOfWork.TrainerDailyRevenueRepository.GetRecordsForFullMonths(allRecords);

                int monthsOfData = unitOfWork.TrainerDailyRevenueRepository.GetAllMonthCountsFromData(fullMonthRecords);

                var confidence = PredictionConfidenceHelper.DetermineConfidenceLevel(monthsOfData);

                // prediction doesn't go through if there is insufficient data
                if(confidence == ML.Enums.PredictionConfidence.Insufficient)
                {
                    return BadRequest(new ApiResponseDto<PredictionResultDto> {Data = null, Message = $"Need at least 2 months of data to make predictions. You have {monthsOfData} month(s).", Success = false});
                }

                var metrics = await trainingService.TrainModelAsync(trainerId);
                
                var prediction = await predictionService.PredictNextMonthRevenueAsync(trainerId);

                var (lowerBound, upperBound) = PredictionConfidenceHelper.CalculatePredictionRange(prediction, metrics.MeanAbsoluteError, confidence);

                var monthPredictedFor = DateTime.UtcNow.AddMonths(1).ToString("MMMM");

                var predictionResultData = new PredictionResultDto
                {
                    TrainerId = trainerId,
                    PredictedRevenue = prediction,
                    LowerBound = (float?)Math.Round(lowerBound, 0),
                    UpperBound = (float?)Math.Round(upperBound, 0),
                    Currency = trainer?.DefaultCurrency ?? null,
                    PredictedDate = DateTime.Now,
                    Confidence = confidence.ToString(),
                    RSquared = metrics.RSquared,
                    MonthsOfData = monthsOfData,
                    Message = PredictionConfidenceHelper.GetConfidenceMessage(confidence, metrics.RSquared)
                };

                return Ok(new ApiResponseDto<PredictionResultDto> { Data = predictionResultData, Message = $"Prediction of {prediction:F2} {trainer?.DefaultCurrency} made for the month of {monthPredictedFor} with {confidence} confidence", Success = true });
            }
            catch (FileNotFoundException)
            {
                return NotFound(new ApiResponseDto<PredictionResultDto>{ Data = null, Message = "No trained model found. Please train the model first.", Success = false });
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResponseDto<PredictionResultDto>{ Data = null, Message = $"Prediction failed: {ex.Message}", Success = false });
            }

        }
        /// <summary>
        /// Trains a revenue prediction model for the specified trainer using all available tracked revenue records.
        /// </summary>
        /// <remarks>Returns a bad request response if the specified trainer does not exist or if model
        /// training cannot be performed due to invalid input or state.</remarks>
        /// <returns>An ActionResult containing an ApiResponseDto with the model training metrics if successful; otherwise, an
        /// error response with details about the failure.</returns>
        [HttpPost("trainRevenueModel")]
        public async Task<ActionResult<ApiResponseDto<ModelMetrics>>> TrainRevenueModelAsync()
        {
            try
            {
                var metrics = await trainingService.TrainModelAsync(currentUserAccessor.GetUserId());

                return Ok(new ApiResponseDto<ModelMetrics>{ Data = metrics, Message = $"Model trained successfully. R² = {metrics.RSquared:F3}", Success = true });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new ApiResponseDto<ModelMetrics>{ Data = null, Message = ex.Message, Success = false });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new ApiResponseDto<ModelMetrics>{ Data = null, Message = ex.Message, Success = false });
            }
        }
    }
}
