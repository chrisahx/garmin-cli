# Garmin CLI data reference

This reference covers important modeled fields, not every field in Garmin's wider API. Property names below are the emitted JSON names, including uppercase acronyms. Inspect the returned object before building a query; nullable fields are generally omitted, and some collection properties normalize absent/null input to empty arrays. An empty collection does not establish that the device captured no events.

## Response shapes and relationships

| Command | Shape inside outer `.data` |
| --- | --- |
| `activities list`, `activities workouts`, `activities types`, `activities summary` | Array. |
| `activities get` | Activity object. |
| `activities download` | `{path, size}`; absolute local path and byte count. |
| `stats steps`, `stats stress`, `stats hydration`, `weight all` | Array of daily observations or measurements. |
| `stats daily` | Daily summary object. |
| `stats dailies` | Object with its own `data` array: records are at `.data.data`, not `.data[]`. |
| `weight range`, `goals` | Range objects with nested collections. |
| `hr-zones`, `maxmet` | Array. |
| `hrv range` | Object containing `hrvSummaries`, or null on HTTP 204. |
| `hrv day` | Object containing `hrvSummary` and `hrvReadings`, or null on HTTP 204. |
| `sleep day`, `spo2`, `heart-rate`, `nutrition` | Object. |
| `sleep summaries`, `body-battery`, `fitnessage` | Array. |
| `cycle dayview`, `cycle summary`, `profile`, `auth status` | Object. |

- Activity `activityId` is the input to activity get/workouts/download. `parentId` links child activities to a parent; `activityUUID` is a different identifier. Wellness summaries use `activityUuid`; do not assume every summary maps one-to-one to an activity search record.
- IDs are 64-bit integers. Preserve them exactly; avoid tooling that rounds large JSON integers (such as ordinary JavaScript numbers above 2^53−1).
- Most daily records use `calendarDate`; Body Battery uses `date`; daily weight summaries use `summaryDate`. These labels, not arbitrary UTC truncation, should guide daily joins.
- `ConnectDate` and `ConnectTimestamp` objects contain `date` (UTC date-time) and `localDate` (user-local calendar date). For example wellness activity summaries use `calendarDate.localDate`.
- Keep local and GMT timestamps distinct. Date/time representations vary between resources; some are strings, some ISO date-times, and weight measurement `date`/`timestampGMT` are epoch milliseconds.
- Use units encoded in field names (`*Seconds`, `*Milliseconds`, `*Meters`, `*InML`, `*InGrams`). For generic names such as `weight`, `distance`, `duration`, or `totalDistance`, verify the API's unit before labeling or converting. Profile preferences control display expectations, not necessarily wire units. Do not mix seconds, milliseconds, minutes, meters, or kilometers.

## Activities

### Search: `activities list`

Metrics are flat: `activityId`, `activityName`, `description`, `startTimeLocal`, `startTimeGMT`, `activityType`, `distance`, `duration`, `elapsedDuration`, `movingDuration`, `elevationGain`, `elevationLoss`, `averageSpeed`, `maxSpeed`, `calories`, `bmrCalories`, `averageHR`, `maxHR`, `steps`.

Other modeled information includes `parentId`, `isParent`, `isManualActivity`, `sportTypeId`, `lapCount`, `locationName`, start/end latitude and longitude, `avgPower`, `maxPower`, `normPower`, training effects, `trainingStressScore`, `intensityFactor`, `activityTrainingLoad`, and `splitSummaries`. Availability depends on activity type and device. An absent power or training-effect value is not zero.

`activityType.typeKey` identifies the type. `activities types` returns `{key, parent}` objects; use these to discover keys. A full activity can expose different field names from its search summary.

### Details: `activities get ID`

- Identity and context: `activityId`, `activityUUID`, `activityName`, `description`, `userProfileId`, `parentId`, `parentName`, `isMultiSportParent`, `locationName`.
- Nested metadata: `activityTypeDTO`, `eventTypeDTO`, `accessControlRuleDTO`, `timeZoneUnitDTO`, `metadataDTO`, `deviceDisplayUnitsDTO`.
- Metrics are under **`summaryDTO`**, not `summaryDto`: `startTimeLocal`, `startTimeGMT`, `distance`, `duration`, `movingDuration`, `elapsedDuration`, `elevationGain`, `elevationLoss`, `averageSpeed`, `maxSpeed`, `calories`, `averageHR`, `maxHR`, `averagePower`, `normalizedPower`, training effects, `steps`, and sport-specific metrics.
- `splitSummaries` may describe portions of the same activity, not additional independent activities. Do not sum splits and the overall total together.

### Workouts and wellness summaries

`activities workouts ID` returns `index`, `workoutName`, `timeCreated`, `sport`, `manufacturer`, `multisportSet`, `steps`, `workoutPhrase`. These describe associated workouts, not proof that every prescribed step was performed.

`activities summary START END` returns wellness records with `activityUuid`, `calendarDate` (ConnectDate), `activityName`, `notes`, `wellnessActivityType`, GMT/local start/end timestamps, `summaryTypeDataList`, `timeInZoneList`, and `deviceMetaData`. Do not concatenate these with activity search results and count them as separate sessions without reconciliation.

## Daily health statistics

| Resource | Important fields |
| --- | --- |
| Steps | `calendarDate`, `totalSteps`, `totalDistance`, `stepGoal`. |
| Stress | `calendarDate`, `values` (dictionary of named numeric chart values). Inspect keys; do not assume every number is a stress score or duration. |
| Hydration | `calendarDate`, `valueInML`, `goalInML`. Milliliters, not liters. |
| Daily summary | Flat fields: `calendarDate`, `totalSteps`, `dailyStepGoal`, `totalDistanceMeters`, `wellnessDistanceMeters`, calorie fields, `minHeartRate`, `maxHeartRate`, `restingHeartRate`, `averageStressLevel`, `maxStressLevel`, stress durations, `moderateIntensityMinutes`, `vigorousIntensityMinutes`, Body Battery fields, and data-inclusion flags. |
| V2 daily records | `calendarDate` and nested `movement`, `calories`, `heartRate`, `intensityMinutes`, `stress`, `bodyBattery`, `hydration`, `respiration`, `pulseOx`, `wellnessChronology`, `jetLag`. Not the same flat schema as `stats daily`. For example steps are `movement.steps.value`, their goal is `movement.steps.goal`, resting HR is `heartRate.restingValue`, and stress average is `stress.avgLevel`. V2 stress durations use `*InMillis`. |

Daily summaries distinguish `totalKilocalories`, `activeKilocalories`, `bmrKilocalories`, `consumedKilocalories`, and `remainingKilocalories`; these are not interchangeable. Do not add components to a total that already includes them. Fields such as `includesWellnessData`, `includesActivityData`, and `includesCalorieConsumedData` help describe coverage. A missing food log does not prove no food was consumed.

## Weight, goals, zones, and VO2 max

- `weight all`: measurement objects with `date`, `calendarDate`, `timestampGMT`, `weight`, `weightDelta`, `bmi`, `bodyFat`, `bodyWater`, `boneMass`, `muscleMass`, `physiqueRating`, `visceralFat`, `metabolicAge`. Epoch times are in milliseconds. Do not assume `weight` is already kilograms.
- `weight range`: `dailyWeightSummaries[]`, `totalAverage`, `previousDateWeight`, `nextDateWeight`. Each daily summary has `summaryDate`, `numOfWeightEntries`, `minWeight`, `maxWeight`, `latestWeight`, and optional `allWeightMetrics`. Request `--include-all` when individual readings matter. The service's range average need not equal an unweighted mean of daily averages.
- `goals`: `userGoals[]` and `userGoalRanges[]`. Goal fields include category/type, `goalName`, `goalValue`, `trackingPeriodType`, and Connect-style start/end dates. Range bounds explicitly include `lowWeightGoalInGrams` and `highWeightGoalInGrams`; do not infer every other numeric field has the same unit.
- `hr-zones`: `sport`, `trainingMethod`, `restingHeartRateUsed`, `lactateThresholdHeartRateUsed`, `maxHeartRateUsed`, `restingHrAutoUpdateUsed`, and `zone1Floor` through `zone5Floor`. Floors are boundaries, not measured time in each zone. Do not manufacture upper boundaries or assume all sports share zones.
- `maxmet`: each record can contain `generic`, `cycling`, and `rowing` objects with `calendarDate`, `vo2MaxPreciseValue`, and `vo2MaxValue`. Keep sport-specific estimates separate; these are not direct lab measurements.

## HRV, sleep, and Body Battery

- `hrv range`: `hrvSummaries[]` with `calendarDate`, `weeklyAvg`, `lastNightAvg`, `lastNight5MinHigh`, `baseline`, `status`, `feedbackPhrase`, `createTimeStamp`. `baseline` has `lowUpper`, `balancedLow`, `balancedUpper`, `markerValue`. A rolling weekly average is not another nightly sample.
- `hrv day`: `hrvSummary`, `hrvReadings[]` (`hrvValue`, `readingTimeGMT`, `readingTimeLocal`), and overall/sleep window timestamps. Neither HRV resource returning null is a zero-valued reading.
- Sleep: `calendarDate`, `sleepTimeSeconds`, `napTimeSeconds`, `deepSleepSeconds`, `lightSleepSeconds`, `remSleepSeconds`, `awakeSleepSeconds`, `unmeasurableSleepSeconds`; GMT/local sleep start/end timestamps; confirmation/device flags; `sleepScores`; respiration, SpO2 and heart rate summaries; notes and feedback. Convert seconds explicitly for hours/minutes. Do not add stage totals to `sleepTimeSeconds`, or assume naps/awake time are already included or excluded without checking semantics. `sleepScores` is a dictionary of score objects, not a scalar.
- Body Battery: `date`, `charged`, `drained`, GMT/local start/end timestamps, `bodyBatteryValuesArray`, `bodyBatteryValueDescriptorDTOList`, feedback and activity events. Charged/drained totals are not the current Body Battery level. Events can include `eventType`, `durationInMilliseconds`, `bodyBatteryImpact`, and feedback strings.

## SpO2 and heart rate

SpO2 includes `calendarDate`, `averageSpO2`, `lowestSpO2`, `lastSevenDaysAvgSpO2`, `latestSpO2`, latest-reading timestamps, `avgSleepSpO2`, `avgTomorrowSleepSpO2`, plus single-value/hourly arrays and descriptor lists. Do not combine tomorrow's sleep summary with the selected night's summary as though they were one observation.

Heart rate includes `calendarDate`, `maxHeartRate`, `minHeartRate`, `restingHeartRate`, `lastSevenDaysAvgRestingHeartRate`, abnormal-HR threshold fields, `abnormalHRValuesArray`, `heartRateValueDescriptors`, and `heartRateValues`. Daily resting HR is not the average of all sampled HR values.

**Descriptor-driven arrays:** Body Battery, heart rate, and SpO2 expose rows alongside descriptor lists. Read the descriptors to establish column indexes, keys, units, and timestamp meaning before decoding. Rows can contain mixed JSON values, nulls, or missing observations. Do not hardcode a universal `[timestamp, value]` layout or turn undocumented negative/sentinel values into real physiology. Unevenly sampled readings should not be treated as equal-duration measurements without justification.

## Nutrition, fitness age, cycle, and profile

- Nutrition: `mealDate`, `dayStartTime`, `dayEndTime`, `dailyNutritionContent`, `dailyNutritionGoals`, `loggedFoodsWithServingSizes`, `mealDetails`. Additional content depends on requested flags. Keep serving quantities, nutrient units, daily totals, and goals distinct; do not sum an aggregate and its component foods twice.
- Fitness age: array of `chronologicalAge`, `fitnessAge`, `achievableFitnessAge`, `previousFitnessAge`, `components`, `lastUpdated`, `invalidReason`. Check validity and update date before comparing estimates. Achievable fitness age is a modeled target, not a guarantee.
- Cycle day view: `dayLog`, `daySummary`, `weightGoals`. Cycle summary: `analysis`, `currentPhase`, `cycleType`, `dayInCycle`, `daysUntilNextPhase`, date fields, `predictedCycle`, `predictedCycleLength`, `predictedOvulationDate`, fertility/pregnancy fields, and feedback. Predictions are not confirmed biological events or contraception guidance. Retrieve only when relevant and requested.
- Profile: `displayName`, `preferredLocale`, `measurementSystem`, `timeZone`, date/time/number formats, hydration units/containers, other preferred units, wheelchair mode, and training-day preferences. This is a settings resource, not an unrestricted identity/profile API.

## Local authentication status

`auth status` returns `state` (`environment`, `signed_out`, or `local`), optional `keyProvider` and `cachedTokenExpiresAt`, plus `warnings[]`. Missing fields are omitted. Warnings have `code` and `message`. It does not call Garmin or verify remote permissions; an existing local login can still have an expired cached token. Normal data requests can re-exchange the saved personal API key through the CLI's existing auth implementation; do not implement your own token handling.
