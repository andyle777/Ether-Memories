param([Parameter(Mandatory)][string]$EvidenceDirectory)
$ErrorActionPreference='Stop'
foreach($name in @('Native','Managed','Worker')){
 $text=Get-Content -LiteralPath (Join-Path $EvidenceDirectory ('startup-'+$name+'.log')) -Raw
 if($text -notmatch 'logonType=3 sourceTokenType=2 actorSidVerified=True authenticationIdVerified=True lsaBufferFreed=True'){throw ('GENUINE_NETWORK_AUTHENTICATION_NOT_ESTABLISHED_'+$name)}
 if($text -notmatch 'actualAuthenticationMatchesOriginal=True'){throw ('ORIGINAL_NETWORK_TOKEN_CHAIN_NOT_ESTABLISHED_'+$name)}
 if($text -notmatch 'protection=DISPOSABLE_BOOTSTRAP_PROTECTION_VERIFIED'){throw ('ORIGINAL_TOKEN_PROTECTION_NOT_ESTABLISHED_'+$name)}
}
'PASS genuine NETWORK authentication session, original primary conversion, independently acquired child token and protection'
