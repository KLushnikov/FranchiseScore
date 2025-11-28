# Bayesian Shrinkage Approach (Theory)

## Overview

The Bayesian shrinkage (or Bayesian averaging) approach is a method used to estimate the true underlying rating of items when data is sparse or varies in reliability. It is widely applied in recommendation systems, franchise ratings, and aggregating user feedback where some items have few ratings and others have many.

The main idea is to "shrink" the observed ratings toward a global average (prior) depending on the confidence in each item's data. Items with few ratings are adjusted more towards the prior, while items with many ratings are adjusted less.

---

## Theoretical Background

### 1. Notation

Let:

$$R_{i}$$ — the observed average rating of item $$i$$
$$v_{i}$$ — the number of ratings (votes) for item $$i$$
$$C$$ — the global average rating (the prior)
$$m$$ — the shrinkage parameter (also called "weight of the prior")

### 2. Bayesian Shrinkage Formula

The adjusted (shrinkage) rating for an item $$i$$ is:

$$
\tilde{R}_{i} = \frac{v_{i}}{v_{i} + m} \cdot R_{i} + \frac{m}{v_{i} + m} \cdot C
$$

Where:

-- Items with large $$v_{i}$$ will have $$\tilde{R}_{i} \approx R_{i}$$
-- Items with small $$v_{i}$$ will have $$\tilde{R}_{i}$$ closer to $$C$$

**Interpretation:**

● $$m$$ represents the number of "pseudo-ratings" contributing to the prior.
● This formula is essentially a weighted average between the observed rating and the prior.

### 3. Choice of Parameters

● **C (Prior):** Usually the overall weighted average of all items. $$
C = \frac{\sum_{i} v_{i} \cdot R_{i}}{\sum_{i} v_{i}}
 $$
● **m (Shrinkage factor):** Controls the degree of shrinkage:
  -- Higher $$m$$ → more shrinkage toward prior (useful if ratings are noisy).
  -- Lower $$m$$ → less shrinkage (ratings rely more on observed values).

### 4. Aggregating for a Franchise or Collection

To compute a franchise rating where each item has a shrinkage-adjusted rating $\tilde{R}_{i}$, we can take a weighted average:

1. **Weighted by votes:**

$$
R_{franchise} = \frac{\sum_{i} v_{i} \cdot \tilde{R}_{i}}{\sum_{i} v_{i}}
$$

2. **Logarithmic weights:**

$$
w_{i} = \log(1 + v_{i}) \\
R_{franchise} = \frac{\sum_{i} w_{i} \cdot \tilde{R}_{i}}{\sum_{i} w_{i}}
$$

Using logarithmic weights reduces the influence of extremely popular items while still favoring items with more data.

### 5. Advantages

● Reduces noise in items with few ratings
● Prevents extreme ratings from dominating aggregated scores
● Flexible: can tune $$m$$ and optionally use log weights
● Simple and computationally efficient

### 6. Applications

● Movie or game franchise ratings
● Product reviews aggregation
● Recommendation systems
● Any situation with heterogeneous numbers of ratings per item

---

**References:**

Wikipedia contributors. [Bayesian average](https://en.wikipedia.org/wiki/Bayesian_average)