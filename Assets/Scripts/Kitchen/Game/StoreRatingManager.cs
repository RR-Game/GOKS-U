using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Tracks the kiosk's 0.1-10 star rating. Every served or lost customer shifts the rating,
    /// and the rating controls how many customers are attracted to the kiosk.
    /// </summary>
    public class StoreRatingManager : MonoBehaviour
    {
        [Header("Rating")]
        [SerializeField, Range(0.1f, 10f)] private float startingRating = 0.5f;
        [SerializeField, Range(0.1f, 10f)] private float minimumRating = 0.1f;
        [SerializeField, Range(0.1f, 10f)] private float maximumRating = 10f;

        [Header("Review Impact")]
        [Tooltip("How strongly one good review moves the average rating.")]
        [SerializeField, Range(0.005f, 0.5f)] private float servedReviewWeight = 0.04f;

        [Tooltip("How strongly one customer walking out moves the average rating.")]
        [SerializeField, Range(0.005f, 0.5f)] private float walkoutReviewWeight = 0.08f;

        private float _rating;
        private int _totalReviews;
        private int _goodReviews;
        private int _badReviews;

        public event Action OnRatingChanged;

        public float Rating => _rating;
        public int TotalReviews => _totalReviews;
        public int GoodReviews => _goodReviews;
        public int BadReviews => _badReviews;

        public string RatingLabel =>
            $"Rating: {_rating:0.0}/10";

        public string RatingSummary =>
            $"{_rating:0.0}/10  ({CustomerFlowPercent}% pelanggan)";

        /// <summary>
        /// Multiplier applied to the customer spawn interval. Values below 1 mean
        /// customers arrive faster; values above 1 mean the kiosk is quieter.
        /// </summary>
        public float PopularitySpawnMultiplier
        {
            get
            {
                float rating = Mathf.Clamp(_rating, minimumRating, maximumRating);

                // 0.1 => ~3.0x slower, 3 => ~1.4x, 5 => ~1.0x, 8 => ~0.55x, 10 => ~0.35x
                if (rating <= 3f)
                {
                    return Mathf.Lerp(3.0f, 1.4f, Mathf.InverseLerp(0.1f, 3f, rating));
                }

                if (rating <= 5f)
                {
                    return Mathf.Lerp(1.4f, 1.0f, Mathf.InverseLerp(3f, 5f, rating));
                }

                if (rating <= 8f)
                {
                    return Mathf.Lerp(1.0f, 0.55f, Mathf.InverseLerp(5f, 8f, rating));
                }

                return Mathf.Lerp(0.55f, 0.35f, Mathf.InverseLerp(8f, 10f, rating));
            }
        }

        /// <summary>Readable customer attraction percentage shown on the HUD.</summary>
        public int CustomerFlowPercent =>
            Mathf.RoundToInt(100f / Mathf.Max(0.01f, PopularitySpawnMultiplier));

        private void Awake()
        {
            _rating = Mathf.Clamp(startingRating, minimumRating, maximumRating);
        }

        public void Configure(float initialRating = 0.5f)
        {
            startingRating = Mathf.Clamp(initialRating, minimumRating, maximumRating);
            _rating = Mathf.Clamp(startingRating, minimumRating, maximumRating);
            _totalReviews = 0;
            _goodReviews = 0;
            _badReviews = 0;
            OnRatingChanged?.Invoke();
        }

        /// <summary>Registers a completed order. Review score is on the 1-10 scale.</summary>
        public void RecordServedCustomer(float reviewScore)
        {
            reviewScore = Mathf.Clamp(reviewScore, minimumRating, maximumRating);
            _totalReviews++;

            if (reviewScore >= 7f)
            {
                _goodReviews++;
            }
            else if (reviewScore <= 4.5f)
            {
                _badReviews++;
            }

            ApplyReview(reviewScore, servedReviewWeight);
        }

        /// <summary>Registers a customer who left because they waited too long.</summary>
        public void RecordWalkout()
        {
            _totalReviews++;
            _badReviews++;
            ApplyReview(minimumRating, walkoutReviewWeight);
        }

        /// <summary>Sets the rating directly, useful for debug/save loading.</summary>
        public void SetRating(float value)
        {
            _rating = Mathf.Clamp(value, minimumRating, maximumRating);
            OnRatingChanged?.Invoke();
        }

        private void ApplyReview(float reviewScore, float weight)
        {
            _rating = Mathf.Clamp(
                Mathf.Lerp(_rating, reviewScore, weight),
                minimumRating,
                maximumRating);

            OnRatingChanged?.Invoke();
        }
    }
}
