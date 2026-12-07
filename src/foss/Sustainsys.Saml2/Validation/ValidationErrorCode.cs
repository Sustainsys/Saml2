// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

namespace Sustainsys.Saml2.Validation;

/// <summary>
/// Validation error reasons.
/// </summary>
public enum ValidationErrorCode
{
    /// <summary>
    /// Expected RelayState is missing.
    /// </summary>
    MissingRelayState = 1,
    
    /// <summary>
    /// Subject element is missing.
    /// </summary>
    MissingSubject = 2,
    
    /// <summary>
    /// SubjectConfirmation element is missing.
    /// </summary>
    MissingSubjectConfirmation = 3,

    /// <summary>
    /// SubjectConfirmationMethod element is missing.
    /// </summary>
    MissingSubjectConfirmationMethod = 4,
    
    /// <summary>
    /// SubjectConfirmationMethodData element is missing.
    /// </summary>
    MissingSubjectConfirmationData = 5,
    
    /// <summary>
    /// The Recipient in SubjectConfirmationData is invalid.
    /// </summary>
    InvalidSubjectConfirmationDataRecipient = 6,
    
    /// <summary>
    /// SubjectConfirmationMethod is not bearer.
    /// </summary>
    SubjectConfirmationMethodNotBearer = 7,
    
    /// <summary>
    /// Missing NotOnOrAfter in SubjectConfirmationData.
    /// </summary>
    MissingSubjectConfirmationDataNotOnOrAfter = 8,
    
    /// <summary>
    /// Conditions contains NotBefore.
    /// </summary>
    NotBeforePresent = 9,
    
    /// <summary>
    /// The InResponseTo value is not the expected.
    /// </summary>
    MissingInResponseTo = 10,

    /// <summary>
    /// Recipient is missing in SubjectConfirmationData
    /// </summary>
    MissingSubjectConfirmationDataRecipient = 11,

    /// <summary>
    /// SubjectConfirmationData NotOnOrAfter has passed.
    /// </summary>
    SubjectConfirmationDataNotOnOrAfterPassed = 12,
    
    /// <summary>
    /// The AudienceRestriction is invalid.
    /// </summary>
    InvalidAudience = 13,
    
    /// <summary>
    /// The AudienceRestriction is missing.
    /// </summary>
    MissingAudienceRestriction = 14,
    
    /// <summary>
    /// Conditions NotOnOrAfter has passed.
    /// </summary>
    ConditionDataNotOnOrAfterPassed = 15,
    
    /// <summary>
    /// Conditions NotBefore is in the future.
    /// </summary>
    ConditionNotBeforeFuture = 16,
    
    /// <summary>
    /// Conditions element is missing.
    /// </summary>
    MissingConditions = 17,
    
    /// <summary>
    /// Issuer element is missing.
    /// </summary>
    MissingIssuer = 18,
    
    /// <summary>
    /// The issuer is incorrect
    /// </summary>
    InvalidIssuer = 19,
    
    /// <summary>
    /// The issuer format is incorrect
    /// </summary>
    InvalidIssuerFormat = 20,
    
    /// <summary>
    /// The TrustLevel is lower than required.
    /// </summary>
    TrustLevelTooLow = 21,
    
    /// <summary>
    /// The AuthnStatement element is missing.
    /// </summary>
    MissingAuthnStatement = 22,
    
    /// <summary>
    /// TheAuthnContext element is missing.
    /// </summary>
    MissingAuthnContext = 23,
    
    /// <summary>
    /// InResponseTo in the received message is incorrect.
    /// </summary>
    InvalidInResponseTo = 24,
    
    /// <summary>
    /// AuthnContextClassRef is missing
    /// </summary>
    MissingAuthnContextClassRef = 25,
}
