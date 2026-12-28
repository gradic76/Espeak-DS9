// Calls the eSpeak library the way the SAPI wrapper does for a bookmark
// (AddNameData + embedded "M" command, wide text, KEEP_NAMEDATA) and prints
// every event the engine returns. Usage: marktest <dir containing espeak-data>
#include <stdio.h>
#include <wchar.h>
#include "src/speak_lib.h"

extern int AddNameData(const char *name, int wide);
extern void InitNamedata(void);

static int samples = 0;

static int Callback(short *wav, int numsamples, espeak_EVENT *events)
{
	samples += numsamples;
	for (espeak_EVENT *e = events; e->type != 0; e++)
	{
		printf("event type=%d text_pos=%d audio_ms=%d", e->type, e->text_position, e->audio_position);
		if (e->type == espeakEVENT_MARK)
			printf(" name_ptr=%p name=\"%ls\"", (void *)e->id.name, (const wchar_t *)e->id.name);
		printf("\n");
	}
	fflush(stdout);
	return 0;
}

int main(int argc, char **argv)
{
	int rate = espeak_Initialize(AUDIO_OUTPUT_SYNCHRONOUS, 100, argc > 1 ? argv[1] : NULL, 1);
	printf("init rate=%d pointer_size=%d\n", rate, (int)sizeof(void *));
	espeak_SetSynthCallback(Callback);
	espeak_SetVoiceByName("hr");

	InitNamedata();
	wchar_t text[200];
	int i1 = AddNameData((const char *)L"jedan", 1);
	int i2 = AddNameData((const char *)L"dva", 1);
	printf("name index jedan=%d dva=%d\n", i1, i2);
	swprintf(text, 200, L"Prvi dio \001%dM drugi dio \001%dM kraj. ", i1, i2);
	espeak_ERROR r = espeak_Synth(text, 0, 0, POS_CHARACTER, 0, espeakCHARS_WCHAR | espeakKEEP_NAMEDATA | espeakPHONEMES, NULL, NULL);
	printf("synth result=%d samples=%d\n", (int)r, samples);
	return 0;
}
